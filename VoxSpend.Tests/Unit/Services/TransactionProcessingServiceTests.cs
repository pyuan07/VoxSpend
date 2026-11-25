using FluentAssertions;
using Moq;
using VoxSpend.Core.DTOs;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Interfaces.AI;
using VoxSpend.Core.Interfaces.Voices;
using VoxSpend.Core.Services;
using VoxSpend.Core.Services.TransactionExtraction;
using VoxSpend.Data.Enums;
using VoxSpend.Tests.Helpers;

namespace VoxSpend.Tests.Unit.Services;

/// <summary>
/// Scenario: the user says or types one or more transactions; the AI output is post-processed
/// with the user's currency and only accounts and categories that belong to them.
/// </summary>
[TestFixture]
public class TransactionProcessingServiceTests : TestBase
{
    private readonly Guid _userId = Guid.NewGuid();
    private Mock<IAiService> _ai = null!;
    private Mock<IAccountService> _accounts = null!;
    private Mock<ICategoryService> _categories = null!;
    private TransactionProcessingService _service = null!;

    [SetUp]
    public override void Setup()
    {
        base.Setup();
        _ai = new Mock<IAiService>();
        _accounts = new Mock<IAccountService>();
        _categories = new Mock<ICategoryService>();

        var users = TestMockFactory.CreateUserServiceMock();
        users.Setup(u => u.GetUserByIdAsync(_userId))
            .ReturnsAsync(DataBuilder.CreateUser(u => { u.Id = _userId; u.DefaultCurrency = CurrencyCode.MYR; }));

        _accounts.Setup(a => a.GetUserAccountsAsync(_userId))
            .ReturnsAsync(new[] { Account(7, isDefault: false), Account(42, isDefault: true) });
        _categories.Setup(c => c.GetCategoriesAsync(_userId))
            .ReturnsAsync(new[] { new CategoryDto { Id = 1, Name = "Food", Type = TransactionType.Expense } });

        var aiProvider = new Mock<IAiServiceProvider>();
        aiProvider.Setup(p => p.Get(It.IsAny<string?>(), It.IsAny<string?>())).Returns(_ai.Object);

        _service = new TransactionProcessingService(
            aiProvider.Object, new Mock<IVoiceService>().Object, users.Object, _accounts.Object, _categories.Object);
    }

    private void AiReturns(params ExtractedTransaction[] extracted) =>
        _ai.Setup(a => a.ProcessAsync<ExtractionResponse>(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<float>(), It.IsAny<int>()))
            .ReturnsAsync(new ExtractionResponse { Transactions = extracted.ToList() });

    private static AccountDto Account(int id, bool isDefault) => new()
    {
        Id = id, Name = $"Account {id}", Currency = "MYR", Icon = "wallet", Color = "#000000", IsActive = true, IsDefault = isDefault
    };

    private static ExtractedTransaction Lunch(int? accountId = null) => new()
    {
        Description = "Lunch", Amount = 12m, Type = "expense", CategoryId = 1, AccountId = accountId
    };

    [Test]
    public async Task UsesDefaultAccountAndUserCurrency()
    {
        AiReturns(Lunch(), Lunch());

        var result = await _service.ExtractFromTextAsync("lunch 12 and gas 40", _userId);

        result.Should().HaveCount(2).And.OnlyContain(t => t.AccountId == 42 && t.Currency == CurrencyCode.MYR);
    }

    [Test]
    public async Task KeepsAnAccountTheUserNamed()
    {
        AiReturns(Lunch(accountId: 7));

        var result = (await _service.ExtractFromTextAsync("lunch 12 with account 7", _userId)).Single();

        result.AccountId.Should().Be(7);
    }

    [Test]
    public async Task AccountIdNotOwnedByUser_IsReplacedWithTheirDefault()
    {
        AiReturns(Lunch(accountId: 1)); // regression: id 1 may belong to another user

        var result = (await _service.ExtractFromTextAsync("lunch 12", _userId)).Single();

        result.AccountId.Should().Be(42);
    }

    [Test]
    public async Task OnlyAsksForTheUsersOwnCategories()
    {
        AiReturns(Lunch());

        await _service.ExtractFromTextAsync("lunch 12", _userId);

        _categories.Verify(c => c.GetCategoriesAsync(_userId), Times.Once);
        _categories.VerifyNoOtherCalls();
    }

    [Test]
    public async Task AiReturnsNothing_ReturnsEmpty()
    {
        _ai.Setup(a => a.ProcessAsync<ExtractionResponse>(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<float>(), It.IsAny<int>()))
            .ReturnsAsync((ExtractionResponse?)null);

        var result = await _service.ExtractFromTextAsync("mumble", _userId);

        result.Should().BeEmpty();
    }

    [Test]
    public async Task EmptyText_Throws()
    {
        var act = () => _service.ExtractFromTextAsync("   ", _userId);

        await act.Should().ThrowAsync<ArgumentException>();
    }
}
