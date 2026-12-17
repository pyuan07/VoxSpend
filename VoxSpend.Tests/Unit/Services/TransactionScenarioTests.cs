using System.Linq.Expressions;
using FluentAssertions;
using Moq;
using VoxSpend.Core.DTOs;
using VoxSpend.Core.Exceptions;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Models;
using VoxSpend.Core.Services;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;
using VoxSpend.Data.Interfaces.Repositories;
using VoxSpend.Tests.Helpers;

namespace VoxSpend.Tests.Unit.Services;

/// <summary>
/// Scenarios: record / edit / delete a transaction (manually or from voice), including
/// ownership checks, balance effects, transfer pairs and CSV export safety.
/// </summary>
[TestFixture]
public class TransactionScenarioTests : TestBase
{
    private readonly Guid _userId = Guid.NewGuid();
    private Mock<ITransactionRepository> _repo = null!;
    private Mock<ICategoryService> _categories = null!;
    private Mock<ITagService> _tags = null!;
    private Mock<IAccountBalanceService> _balance = null!;
    private TransactionService _service = null!;

    [SetUp]
    public override void Setup()
    {
        base.Setup();
        _repo = TestMockFactory.CreateTransactionRepositoryMock();
        _repo.Setup(r => r.AddAsync(It.IsAny<Transaction>())).ReturnsAsync((Transaction t) => { t.Id = 500; return t; });
        _repo.Setup(r => r.AddRangeAsync(It.IsAny<IEnumerable<Transaction>>()))
            .ReturnsAsync((IEnumerable<Transaction> ts) => { var id = 600; foreach (var t in ts) t.Id = id++; return ts; });

        _categories = new Mock<ICategoryService>();
        _categories.Setup(c => c.GetCategoryByIdAsync(1, _userId)).ReturnsAsync(new CategoryDto { Id = 1, Name = "Food" });
        _categories.Setup(c => c.GetCategoriesAsync(_userId)).ReturnsAsync(new[] { new CategoryDto { Id = 1, Name = "Food" } });

        _tags = new Mock<ITagService>();
        _balance = new Mock<IAccountBalanceService>();
        _balance.Setup(b => b.EnsureAccountAccessibleAsync(It.Is<int>(id => id != 10), _userId))
            .ThrowsAsync(new ValidationException("not yours"));

        _service = new TransactionService(_repo.Object, _categories.Object, _tags.Object, _balance.Object);
    }

    private static CreateTransactionDto NewDto(int accountId = 10, int categoryId = 1) => new()
    {
        Description = "Lunch",
        Amount = 12m,
        Type = TransactionType.Expense,
        CategoryId = categoryId,
        AccountId = accountId,
        Date = DateTimeOffset.UtcNow
    };

    // ---------- Create ----------

    [Test]
    public async Task Create_WithOwnAccount_SavesAndAppliesBalance()
    {
        var created = await _service.CreateTransactionAsync(NewDto(), _userId);

        created.UserId.Should().Be(_userId);
        _balance.Verify(b => b.ApplyTransactionAsync(10, It.Is<MoneyAmounts>(m => m.Amount == 12m), TransactionType.Expense, _userId), Times.Once);
    }

    [Test]
    public async Task Create_WithOtherUsersAccount_ThrowsBeforeSaving()
    {
        var act = () => _service.CreateTransactionAsync(NewDto(accountId: 77), _userId);

        await act.Should().ThrowAsync<ValidationException>();
        _repo.Verify(r => r.AddAsync(It.IsAny<Transaction>()), Times.Never);
    }

    [Test]
    public async Task Create_WithInaccessibleCategory_ThrowsBeforeSaving()
    {
        var act = () => _service.CreateTransactionAsync(NewDto(categoryId: 42), _userId);

        await act.Should().ThrowAsync<ValidationException>();
        _repo.Verify(r => r.AddAsync(It.IsAny<Transaction>()), Times.Never);
    }

    [Test]
    public async Task Create_WithoutAccount_DoesNotTouchBalances()
    {
        await _service.CreateTransactionAsync(NewDto(accountId: 0), _userId);

        _balance.Verify(b => b.ApplyTransactionAsync(It.IsAny<int>(), It.IsAny<MoneyAmounts>(), It.IsAny<TransactionType>(), It.IsAny<Guid>()), Times.Never);
    }

    // ---------- Batch (voice "spent 12 on lunch and 40 on gas") ----------

    [Test]
    public async Task Batch_AssociatesTagsPerTransaction()
    {
        var withTags = NewDto();
        withTags.TagIds = new List<int> { 3 };
        _tags.Setup(t => t.GetTagsByIdsAsync(It.IsAny<IEnumerable<int>>(), _userId))
            .ReturnsAsync(new[] { new Tag { Id = 3, Name = "work", UserId = _userId } });

        await _service.CreateTransactionByBatchAsync(new[] { withTags, NewDto() }, _userId);

        _tags.Verify(t => t.AssociateTagsWithTransactionAsync(600L, It.Is<IEnumerable<int>>(l => l.SequenceEqual(new[] { 3 }))), Times.Once);
        _balance.Verify(b => b.ApplyTransactionAsync(10, It.Is<MoneyAmounts>(m => m.Amount == 12m), TransactionType.Expense, _userId), Times.Exactly(2));
    }

    [Test]
    public async Task Batch_OneForeignAccount_SavesNothing()
    {
        var act = () => _service.CreateTransactionByBatchAsync(new[] { NewDto(), NewDto(accountId: 77) }, _userId);

        await act.Should().ThrowAsync<ValidationException>();
        _repo.Verify(r => r.AddRangeAsync(It.IsAny<IEnumerable<Transaction>>()), Times.Never);
    }

    // ---------- Update ----------

    private Transaction Existing(Action<Transaction>? customize = null)
    {
        var t = new Transaction
        {
            Id = 5, UserId = _userId, AccountId = 10, Amount = 20m,
            Type = TransactionType.Expense, CategoryId = 1, Description = "Old"
        };
        customize?.Invoke(t);
        _repo.Setup(r => r.GetByIdAsync(5L)).ReturnsAsync(t);
        return t;
    }

    private static UpdateTransactionDto UpdateDto(TransactionType type = TransactionType.Income) => new()
    {
        Description = "Salary", Amount = 50m, Type = type, CategoryId = 1, AccountId = 10,
        TransactionDate = DateTimeOffset.UtcNow, Currency = CurrencyCode.USD, TagIds = new List<int>()
    };

    [Test]
    public async Task Update_ChangingType_PersistsTypeAndRebalances()
    {
        var existing = Existing();

        await _service.UpdateTransactionAsync(5, UpdateDto(TransactionType.Income), _userId);

        existing.Type.Should().Be(TransactionType.Income); // regression: type used to be left as Expense
        _balance.Verify(b => b.ReverseTransactionAsync(10, It.Is<MoneyAmounts>(m => m.Amount == 20m), TransactionType.Expense, _userId), Times.Once);
        _balance.Verify(b => b.ApplyTransactionAsync(10, It.Is<MoneyAmounts>(m => m.Amount == 50m), TransactionType.Income, _userId), Times.Once);
    }

    [Test]
    public async Task Update_TransferLeg_IsRejected()
    {
        Existing(t => t.TransferPairId = Guid.NewGuid());

        var act = () => _service.UpdateTransactionAsync(5, UpdateDto(), _userId);

        await act.Should().ThrowAsync<ValidationException>();
        _balance.Verify(b => b.ReverseTransactionAsync(It.IsAny<int>(), It.IsAny<MoneyAmounts>(), It.IsAny<TransactionType>(), It.IsAny<Guid>()), Times.Never);
    }

    [Test]
    public async Task Update_OtherUsersTransaction_IsNotFound()
    {
        Existing(t => t.UserId = Guid.NewGuid());

        var act = () => _service.UpdateTransactionAsync(5, UpdateDto(), _userId);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Test]
    public async Task Update_ToForeignAccount_ThrowsBeforeAnyBalanceChange()
    {
        Existing();
        var dto = UpdateDto();
        dto.AccountId = 77;

        var act = () => _service.UpdateTransactionAsync(5, dto, _userId);

        await act.Should().ThrowAsync<ValidationException>();
        _balance.Verify(b => b.ReverseTransactionAsync(It.IsAny<int>(), It.IsAny<MoneyAmounts>(), It.IsAny<TransactionType>(), It.IsAny<Guid>()), Times.Never);
    }

    // ---------- Delete ----------

    [Test]
    public async Task Delete_TransferLeg_ReversesAndDeletesBothLegs()
    {
        var pair = Guid.NewGuid();
        var outLeg = new Transaction { Id = 1, Description = "t", UserId = _userId, AccountId = 10, Amount = 100m, Type = TransactionType.TransferOut, TransferPairId = pair };
        var inLeg = new Transaction { Id = 2, Description = "t", UserId = _userId, AccountId = 11, Amount = 100m, Type = TransactionType.TransferIn, TransferPairId = pair };
        _repo.Setup(r => r.FirstOrDefaultAsync(It.IsAny<Expression<Func<Transaction, bool>>>())).ReturnsAsync(outLeg);
        _repo.Setup(r => r.FindAsync(It.IsAny<Expression<Func<Transaction, bool>>>())).ReturnsAsync(new[] { outLeg, inLeg });

        await _service.DeleteTransactionAsync(1, _userId);

        _balance.Verify(b => b.ReverseTransactionAsync(10, It.Is<MoneyAmounts>(m => m.Amount == 100m), TransactionType.TransferOut, _userId), Times.Once);
        _balance.Verify(b => b.ReverseTransactionAsync(11, It.Is<MoneyAmounts>(m => m.Amount == 100m), TransactionType.TransferIn, _userId), Times.Once);
        _repo.Verify(r => r.DeleteAsync(outLeg), Times.Once);
        _repo.Verify(r => r.DeleteAsync(inLeg), Times.Once);
    }

    [Test]
    public async Task Delete_OtherUsersTransaction_IsNotFound()
    {
        _repo.Setup(r => r.FirstOrDefaultAsync(It.IsAny<Expression<Func<Transaction, bool>>>()))
            .ReturnsAsync(new Transaction { Id = 1, Description = "t", UserId = Guid.NewGuid() });

        var act = () => _service.DeleteTransactionAsync(1, _userId);

        await act.Should().ThrowAsync<EntityNotFoundException>();
        _repo.Verify(r => r.DeleteAsync(It.IsAny<Transaction>()), Times.Never);
    }

    // ---------- Export ----------

    [TestCase("Lunch", "\"Lunch\"")]
    [TestCase("Say \"hi\"", "\"Say \"\"hi\"\"\"")]
    [TestCase("=HYPERLINK(\"x\")", "\"'=HYPERLINK(\"\"x\"\")\"")]
    [TestCase("+1", "\"'+1\"")]
    [TestCase("-5 refund", "\"'-5 refund\"")]
    [TestCase("@SUM(A1)", "\"'@SUM(A1)\"")]
    [TestCase(null, "\"\"")]
    public void CsvField_QuotesAndNeutralisesFormulas(string? input, string expected)
    {
        TransactionService.CsvField(input).Should().Be(expected);
    }

    [Test]
    public void WithPaging_CapsPageSizeAtMaxPageSize()
    {
        var spec = new VoxSpend.Data.Filters.TransactionFilterSpecification(_userId).WithPaging(1, 5000);
        spec.PageSize.Should().Be(VoxSpend.Data.Filters.TransactionFilterSpecification.MaxPageSize);
    }
}
