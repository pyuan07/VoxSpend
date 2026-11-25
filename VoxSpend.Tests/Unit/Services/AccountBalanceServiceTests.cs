using FluentAssertions;
using Moq;
using VoxSpend.Core.Exceptions;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Models;
using VoxSpend.Core.Services;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;
using VoxSpend.Data.Interfaces.Repositories;

namespace VoxSpend.Tests.Unit.Services;

/// <summary>
/// Scenario: every transaction moves an account balance in the right direction, by the amount that is
/// in the account's currency, and reversing (edit/delete) exactly undoes it.
/// </summary>
[TestFixture]
public class AccountBalanceServiceTests
{
    private readonly Guid _userId = Guid.NewGuid();
    private Mock<IAccountService> _accountService = null!;
    private Mock<IAccountRepository> _accountRepository = null!;
    private AccountBalanceService _service = null!;
    private decimal? _delta;

    [SetUp]
    public void Setup()
    {
        _delta = null;
        _accountService = new Mock<IAccountService>();
        _accountService.Setup(x => x.GetAccountByIdAsync(1, _userId))
            .ReturnsAsync(new Account { Id = 1, UserId = _userId, Name = "Wallet", Balance = 100m, Currency = CurrencyCode.MYR });
        _accountRepository = new Mock<IAccountRepository>();
        _accountRepository.Setup(x => x.AdjustBalanceAsync(1, It.IsAny<decimal>()))
            .Callback<int, decimal>((_, delta) => _delta = delta)
            .Returns(Task.CompletedTask);
        _service = new AccountBalanceService(_accountService.Object, _accountRepository.Object);
    }

    private static MoneyAmounts Myr(decimal amount) => new(amount, CurrencyCode.MYR, null, null);

    [TestCase(TransactionType.Expense, -30)]
    [TestCase(TransactionType.TransferOut, -30)]
    [TestCase(TransactionType.Income, 30)]
    [TestCase(TransactionType.TransferIn, 30)]
    public async Task Apply_MovesBalanceByType(TransactionType type, decimal expectedDelta)
    {
        await _service.ApplyTransactionAsync(1, Myr(30m), type, _userId);

        _delta.Should().Be(expectedDelta);
    }

    [TestCase(TransactionType.Expense, 30)]
    [TestCase(TransactionType.TransferOut, 30)] // regression: used to subtract again
    [TestCase(TransactionType.Income, -30)]
    [TestCase(TransactionType.TransferIn, -30)]   // regression: used to add again
    public async Task Reverse_UndoesApply(TransactionType type, decimal expectedDelta)
    {
        await _service.ReverseTransactionAsync(1, Myr(30m), type, _userId);

        _delta.Should().Be(expectedDelta);
    }

    [Test]
    public async Task Apply_ForeignCurrencyExpense_UsesTheAccountCurrencyAmount()
    {
        // Paid 10 USD from a MYR account: the form stores the MYR figure in OriginalAmount
        var amounts = new MoneyAmounts(10m, CurrencyCode.USD, 47.20m, CurrencyCode.MYR);

        await _service.ApplyTransactionAsync(1, amounts, TransactionType.Expense, _userId);

        _delta.Should().Be(-47.20m);
    }

    [Test]
    public async Task Reverse_CrossCurrencyTransferIncomingLeg_UsesTheConvertedAmount()
    {
        // 100 USD -> 450 MYR: the incoming leg is in MYR, but OriginalAmount holds the 100 USD source amount.
        // Regression: deleting it used to subtract 100 from the MYR account instead of 450.
        var incomingLeg = new MoneyAmounts(450m, CurrencyCode.MYR, 100m, CurrencyCode.USD);

        await _service.ReverseTransactionAsync(1, incomingLeg, TransactionType.TransferIn, _userId);

        _delta.Should().Be(-450m);
    }

    [Test]
    public async Task EnsureAccountAccessible_OtherUsersAccount_Throws()
    {
        var act = () => _service.EnsureAccountAccessibleAsync(99, _userId);

        await act.Should().ThrowAsync<ValidationException>();
    }

    [Test]
    public void MoneyAmounts_WithNoAccountCurrencyLabel_KeepsHistoricalRule()
    {
        new MoneyAmounts(50m, CurrencyCode.USD, 12.5m, CurrencyCode.EUR).In(CurrencyCode.MYR).Should().Be(12.5m);
        new MoneyAmounts(50m, CurrencyCode.USD, null, null).In(CurrencyCode.MYR).Should().Be(50m);
    }
}
