using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using VoxSpend.Core.DTOs;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Services;
using VoxSpend.Data;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;
using VoxSpend.Data.Repositories.Implementations;
using VoxSpend.Tests.Helpers;

namespace VoxSpend.Tests.Unit.Services;

/// <summary>
/// Scenario: a user moves money between their own accounts (same or different currency).
/// Runs against the EF InMemory store with the real repositories.
/// </summary>
[TestFixture]
public class TransferServiceTests : TestBase
{
    private AppDbContext _context = null!;
    private TransferService _service = null!;
    private Mock<ICurrencyRateService> _rates = null!;
    private readonly Guid _userId = Guid.NewGuid();
    private Account _wallet = null!;
    private Account _savings = null!;
    private Account _sgdAccount = null!;
    private Account _strangersAccount = null!;

    [SetUp]
    public override void Setup()
    {
        base.Setup();
        _context = CreateInMemoryDbContext();

        _wallet = NewAccount("Wallet", _userId, 500m, CurrencyCode.MYR);
        _savings = NewAccount("Savings", _userId, 100m, CurrencyCode.MYR);
        _sgdAccount = NewAccount("SGD Account", _userId, 0m, CurrencyCode.SGD);
        _strangersAccount = NewAccount("Not yours", Guid.NewGuid(), 1000m, CurrencyCode.MYR);
        _context.Accounts.AddRange(_wallet, _savings, _sgdAccount, _strangersAccount);
        _context.SaveChanges();

        _rates = new Mock<ICurrencyRateService>();
        var categories = new Mock<ICategoryService>();
        categories.Setup(c => c.GetOrCreateSystemCategoryAsync(It.IsAny<CategoryDto>()))
            .ReturnsAsync(new CategoryDto { Id = 99, Name = "Transfer" });

        _service = new TransferService(
            new AccountRepository(_context),
            new TransactionRepository(_context),
            _rates.Object,
            categories.Object,
            NullLogger<TransferService>.Instance);
    }

    [TearDown]
    public override void TearDown()
    {
        _context.Dispose();
        base.TearDown();
    }

    private static Account NewAccount(string name, Guid userId, decimal balance, CurrencyCode currency) => new()
    {
        Name = name, UserId = userId, Balance = balance, Currency = currency, IsActive = true
    };

    private TransferRequest Request(Account from, Account to, decimal? amount, decimal? customRate = null) => new()
    {
        UserId = _userId,
        FromAccountId = from.Id,
        ToAccountId = to.Id,
        Amount = amount,
        CustomExchangeRate = customRate,
        TransferType = "MoneyTransfer"
    };

    private decimal BalanceOf(Account a) => _context.Accounts.Single(x => x.Id == a.Id).Balance;

    [Test]
    public async Task SameCurrency_MovesMoneyAndCreatesLinkedPair()
    {
        var result = await _service.TransferTransactionsAsync(Request(_wallet, _savings, 200m));

        result.Success.Should().BeTrue();
        BalanceOf(_wallet).Should().Be(300m);
        BalanceOf(_savings).Should().Be(300m);

        var legs = _context.Transactions.ToList();
        legs.Should().HaveCount(2);
        legs.Select(t => t.TransferPairId).Distinct().Should().ContainSingle().Which.Should().NotBeNull();
        legs.Should().ContainSingle(t => t.Type == TransactionType.TransferOut && t.AccountId == _wallet.Id && t.Amount == 200m);
        legs.Should().ContainSingle(t => t.Type == TransactionType.TransferIn && t.AccountId == _savings.Id && t.Amount == 200m);
        legs.Should().OnlyContain(t => t.CategoryId == 99 && t.UserId == _userId);
    }

    [Test]
    public async Task CrossCurrency_UsesRateServiceAndRoundsConvertedAmount()
    {
        _rates.Setup(r => r.GetExchangeRateAsync("MYR", "SGD")).ReturnsAsync(0.3047m);

        var result = await _service.TransferTransactionsAsync(Request(_wallet, _sgdAccount, 100m));

        result.Success.Should().BeTrue();
        result.ConvertedBalance.Should().Be(30.47m);
        BalanceOf(_wallet).Should().Be(400m);
        BalanceOf(_sgdAccount).Should().Be(30.47m);
    }

    [Test]
    public async Task CrossCurrency_WithoutAvailableRate_FailsWithoutMovingMoney()
    {
        _rates.Setup(r => r.GetExchangeRateAsync("MYR", "SGD")).ReturnsAsync((decimal?)null);

        var result = await _service.TransferTransactionsAsync(Request(_wallet, _sgdAccount, 100m));

        result.Success.Should().BeFalse();
        BalanceOf(_wallet).Should().Be(500m);
        _context.Transactions.Should().BeEmpty();
    }

    [TestCase(0)]
    [TestCase(-1.5)]
    public async Task CustomRate_NotPositive_IsRejected(decimal rate)
    {
        var result = await _service.TransferTransactionsAsync(Request(_wallet, _sgdAccount, 100m, rate));

        result.Success.Should().BeFalse();
        BalanceOf(_wallet).Should().Be(500m);
        BalanceOf(_sgdAccount).Should().Be(0m);
    }

    [Test]
    public async Task InsufficientBalance_FailsWithoutMovingMoney()
    {
        var result = await _service.TransferTransactionsAsync(Request(_savings, _wallet, 1000m));

        result.Success.Should().BeFalse();
        BalanceOf(_savings).Should().Be(100m);
        BalanceOf(_wallet).Should().Be(500m);
    }

    [Test]
    public async Task ToSomeoneElsesAccount_IsRejected()
    {
        var result = await _service.TransferTransactionsAsync(Request(_wallet, _strangersAccount, 50m));

        result.Success.Should().BeFalse();
        BalanceOf(_wallet).Should().Be(500m);
        BalanceOf(_strangersAccount).Should().Be(1000m);
    }

    [Test]
    public async Task FromSomeoneElsesAccount_IsRejected()
    {
        var result = await _service.TransferTransactionsAsync(Request(_strangersAccount, _wallet, 50m));

        result.Success.Should().BeFalse();
        BalanceOf(_strangersAccount).Should().Be(1000m);
    }

    [Test]
    public async Task ToSameAccount_IsRejected()
    {
        var result = await _service.TransferTransactionsAsync(Request(_wallet, _wallet, 50m));

        result.Success.Should().BeFalse();
        BalanceOf(_wallet).Should().Be(500m);
    }

    [Test]
    public async Task BalanceSpentAfterItWasRead_DebitIsRefusedAtomically()
    {
        // Another request spends the money between our read and our debit
        var service = _service;
        var result = await service.TransferTransactionsAsync(Request(_savings, _wallet, 80m));
        result.Success.Should().BeTrue();

        var second = await service.TransferTransactionsAsync(Request(_savings, _wallet, 80m));

        second.Success.Should().BeFalse();
        second.Message.Should().Contain("Insufficient balance");
        BalanceOf(_savings).Should().Be(20m);
        _context.Transactions.Should().HaveCount(2, "only the first transfer's two legs were written");
    }

    [Test]
    public async Task UnexpectedFailure_IsNotTurnedIntoAUserMessage()
    {
        _rates.Setup(r => r.GetExchangeRateAsync("MYR", "SGD")).ThrowsAsync(new TimeoutException("db at 10.0.0.5 timed out"));

        var act = () => _service.TransferTransactionsAsync(Request(_wallet, _sgdAccount, 100m));

        await act.Should().ThrowAsync<TimeoutException>("unexpected errors go to the API's exception handling, which hides details");
    }

    // ---------- Deleting an account ----------

    private Account Reload(Account a) => _context.Accounts.Single(x => x.Id == a.Id);

    [Test]
    public async Task DeleteAccount_PositiveBalance_MovesItAndDeactivates()
    {
        var result = await _service.DeleteAccountWithTransferAsync(_savings.Id, _wallet.Id, _userId);

        result.Success.Should().BeTrue();
        BalanceOf(_savings).Should().Be(0m);
        BalanceOf(_wallet).Should().Be(600m);
        Reload(_savings).IsActive.Should().BeFalse();
    }

    [Test]
    public async Task DeleteAccount_ZeroBalance_DeactivatesWithoutATransfer()
    {
        // Regression: used to fail with "No balance to transfer"
        var result = await _service.DeleteAccountWithTransferAsync(_sgdAccount.Id, _wallet.Id, _userId);

        result.Success.Should().BeTrue();
        Reload(_sgdAccount).IsActive.Should().BeFalse();
        _context.Transactions.Should().BeEmpty();
        BalanceOf(_wallet).Should().Be(500m);
    }

    [Test]
    public async Task DeleteAccount_NegativeBalance_SettlesDebtFromTargetEvenIntoOverdraft()
    {
        var card = NewAccount("Card", _userId, -650m, CurrencyCode.MYR);
        _context.Accounts.Add(card);
        _context.SaveChanges();

        var result = await _service.DeleteAccountWithTransferAsync(card.Id, _wallet.Id, _userId);

        result.Success.Should().BeTrue();
        BalanceOf(card).Should().Be(0m);
        BalanceOf(_wallet).Should().Be(-150m, "the debt still exists, now on the target account");
        Reload(card).IsActive.Should().BeFalse();
    }

    [Test]
    public async Task DeleteAccount_NegativeForeignCurrencyBalance_LandsOnExactlyZero()
    {
        var card = NewAccount("SGD card", _userId, -100m, CurrencyCode.SGD);
        _context.Accounts.Add(card);
        _context.SaveChanges();
        _rates.Setup(r => r.GetExchangeRateAsync("MYR", "SGD")).ReturnsAsync(0.3047m);

        var result = await _service.DeleteAccountWithTransferAsync(card.Id, _wallet.Id, _userId);

        result.Success.Should().BeTrue();
        BalanceOf(card).Should().Be(0m);
        BalanceOf(_wallet).Should().Be(500m - 328.19m); // 100 / 0.3047 = 328.19 MYR
    }

    [Test]
    public async Task DeleteAccount_SomeoneElsesAccount_IsRefused()
    {
        var result = await _service.DeleteAccountWithTransferAsync(_strangersAccount.Id, _wallet.Id, _userId);

        result.Success.Should().BeFalse();
        Reload(_strangersAccount).IsActive.Should().BeTrue();
    }
}
