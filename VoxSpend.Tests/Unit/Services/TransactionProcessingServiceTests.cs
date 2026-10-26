using FluentAssertions;
using Moq;
using VoxSpend.Core.DTOs;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Interfaces.AI;
using VoxSpend.Core.Interfaces.Voices;
using VoxSpend.Core.Services;
using VoxSpend.Data.Enums;
using VoxSpend.Tests.Helpers;

namespace VoxSpend.Tests.Unit.Services;

/// <summary>
/// Scenario: the user speaks one or more transactions; the AI output is post-processed
/// with the user's currency and an account that belongs to them.
/// </summary>
[TestFixture]
public class TransactionProcessingServiceTests : TestBase
{
    private readonly Guid _userId = Guid.NewGuid();
    private Mock<IAiService> _ai = null!;
    private Mock<IAccountService> _accounts = null!;
    private TransactionProcessingService _service = null!;

    [SetUp]
    public override void Setup()
    {
        base.Setup();
        _ai = new Mock<IAiService>();
        _accounts = new Mock<IAccountService>();

        var users = TestMockFactory.CreateUserServiceMock();
        users.Setup(u => u.GetUserByIdAsync(_userId))
            .ReturnsAsync(DataBuilder.CreateUser(u => { u.Id = _userId; u.DefaultCurrency = CurrencyCode.MYR; }));

        _service = new TransactionProcessingService(_ai.Object, new Mock<IVoiceService>().Object, users.Object, _accounts.Object);
    }

    private void AiReturns(params CreateTransactionDto[] items) =>
        _ai.Setup(a => a.ProcessCollectionAsync<CreateTransactionDto>(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<float>(), It.IsAny<int>()))
            .ReturnsAsync(items);

    private static AccountDto Account(int id) => new()
    {
        Id = id, Name = $"Account {id}", Currency = "MYR", Icon = "wallet", Color = "#000000"
    };

    private static CreateTransactionDto Item(int accountId = 0) => new()
    {
        Description = "Lunch", Amount = 12m, Type = TransactionType.Expense, CategoryId = 1, AccountId = accountId
    };

    [Test]
    public async Task UsesDefaultAccountAndUserCurrency()
    {
        AiReturns(Item(), Item());
        _accounts.Setup(a => a.GetDefaultAccountAsync(_userId)).ReturnsAsync(Account(42));

        var result = (await _service.ExtractMultipleTransactionsAsync("lunch 12 and gas 40", _userId)).ToList();

        result.Should().HaveCount(2).And.OnlyContain(t => t.AccountId == 42 && t.Currency == CurrencyCode.MYR);
    }

    [Test]
    public async Task NoDefault_FallsBackToFirstOwnAccount()
    {
        AiReturns(Item());
        _accounts.Setup(a => a.GetDefaultAccountAsync(_userId)).ReturnsAsync((AccountDto?)null);
        _accounts.Setup(a => a.GetUserAccountsAsync(_userId)).ReturnsAsync(new[] { Account(7) });

        var result = (await _service.ExtractMultipleTransactionsAsync("lunch 12", _userId)).Single();

        result.AccountId.Should().Be(7);
    }

    [Test]
    public async Task UserWithNoAccounts_GetsNoAccount_NotSomeoneElsesAccountOne()
    {
        AiReturns(Item());
        _accounts.Setup(a => a.GetDefaultAccountAsync(_userId)).ReturnsAsync((AccountDto?)null);
        _accounts.Setup(a => a.GetUserAccountsAsync(_userId)).ReturnsAsync(Array.Empty<AccountDto>());

        var result = (await _service.ExtractMultipleTransactionsAsync("lunch 12", _userId)).Single();

        result.AccountId.Should().Be(0); // regression: used to fall back to account id 1
    }

    [Test]
    public async Task AiReturnsNothing_ReturnsEmpty()
    {
        _ai.Setup(a => a.ProcessCollectionAsync<CreateTransactionDto>(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<float>(), It.IsAny<int>()))
            .ReturnsAsync((IEnumerable<CreateTransactionDto>?)null);

        var result = await _service.ExtractMultipleTransactionsAsync("mumble", _userId);

        result.Should().BeEmpty();
    }

    [Test]
    public async Task EmptyText_Throws()
    {
        var act = () => _service.ExtractMultipleTransactionsAsync("   ", _userId);

        await act.Should().ThrowAsync<ArgumentException>();
    }
}
