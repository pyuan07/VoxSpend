using System.Linq.Expressions;
using FluentAssertions;
using Moq;
using VoxSpend.Core.DTOs;
using VoxSpend.Core.Exceptions;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Services;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;
using VoxSpend.Data.Interfaces.Repositories;

namespace VoxSpend.Tests.Unit.Services;

/// <summary>
/// Scenario: a user manages their accounts. They can only touch their own, one account is the default,
/// an account's currency is fixed once it has transactions, and deleting one settles it into another.
/// </summary>
[TestFixture]
public class AccountServiceTests
{
    private static readonly Guid Me = Guid.NewGuid();

    private Mock<IAccountRepository> _accounts = null!;
    private Mock<ITransactionRepository> _transactions = null!;
    private Mock<ITransferService> _transfers = null!;
    private AccountService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _accounts = new Mock<IAccountRepository>();
        _transactions = new Mock<ITransactionRepository>();
        _transfers = new Mock<ITransferService>();
        _accounts.Setup(a => a.AddAsync(It.IsAny<Account>())).ReturnsAsync((Account a) => a);
        _accounts.Setup(a => a.ExecuteInTransactionAsync(It.IsAny<Func<Task<Account>>>()))
            .Returns((Func<Task<Account>> op) => op());
        _service = new AccountService(_accounts.Object, _transactions.Object, _transfers.Object);
    }

    private Account Existing(int id, Guid? owner = null, bool isDefault = false, CurrencyCode currency = CurrencyCode.USD)
    {
        var account = new Account { Id = id, UserId = owner ?? Me, Name = $"Account {id}", IsDefault = isDefault, IsActive = true, Currency = currency };
        _accounts.Setup(a => a.GetByIdAsync(id)).ReturnsAsync(account);
        return account;
    }

    private static UpdateAccountDto Update(CurrencyCode currency = CurrencyCode.USD, bool isDefault = false) =>
        new() { Name = "Renamed", Icon = "wallet", Color = "#000000", Currency = currency, IsDefault = isDefault, IsActive = true };

    [Test]
    public async Task Create_SetsTheOwner()
    {
        var account = await _service.CreateAccountAsync(new CreateAccountDto { Name = "Wallet", Currency = CurrencyCode.MYR }, Me);

        account.UserId.Should().Be(Me);
        account.Currency.Should().Be(CurrencyCode.MYR);
        _accounts.Verify(a => a.GetDefaultAccountAsync(It.IsAny<Guid>()), Times.Never);
    }

    [Test]
    public async Task Create_AsDefault_ClearsTheOldDefault()
    {
        var old = Existing(1, isDefault: true);
        _accounts.Setup(a => a.GetDefaultAccountAsync(Me)).ReturnsAsync(old);

        await _service.CreateAccountAsync(new CreateAccountDto { Name = "Bank", IsDefault = true }, Me);

        old.IsDefault.Should().BeFalse();
        _accounts.Verify(a => a.UpdateAsync(old), Times.Once);
    }

    [Test]
    public async Task Update_MakingTheDefaultAccountDefaultAgain_KeepsIt()
    {
        var account = Existing(1, isDefault: true);
        _accounts.Setup(a => a.GetDefaultAccountAsync(Me)).ReturnsAsync(account);

        await _service.UpdateAccountAsync(1, Update(isDefault: true), Me);

        account.IsDefault.Should().BeTrue();
        account.Name.Should().Be("Renamed");
    }

    [Test]
    public async Task Update_CurrencyOfAnAccountWithTransactions_IsRefused()
    {
        Existing(1, currency: CurrencyCode.USD);
        _transactions.Setup(t => t.AnyAsync(It.IsAny<Expression<Func<Transaction, bool>>>())).ReturnsAsync(true);

        var act = () => _service.UpdateAccountAsync(1, Update(currency: CurrencyCode.EUR), Me);

        await act.Should().ThrowAsync<ValidationException>().WithMessage("*can't change*");
    }

    [Test]
    public async Task Update_CurrencyOfAnUnusedAccount_IsAllowed()
    {
        var account = Existing(1, currency: CurrencyCode.USD);
        _transactions.Setup(t => t.AnyAsync(It.IsAny<Expression<Func<Transaction, bool>>>())).ReturnsAsync(false);

        await _service.UpdateAccountAsync(1, Update(currency: CurrencyCode.EUR), Me);

        account.Currency.Should().Be(CurrencyCode.EUR);
    }

    [Test]
    public async Task Update_SomeoneElsesAccount_IsRefused()
    {
        Existing(1, owner: Guid.NewGuid());

        var act = () => _service.UpdateAccountAsync(1, Update(), Me);

        await act.Should().ThrowAsync<EntityNotFoundException>();
        _accounts.Verify(a => a.UpdateAsync(It.IsAny<Account>()), Times.Never);
    }

    [Test]
    public async Task Deactivate_AlsoStopsItBeingTheDefault()
    {
        var account = Existing(1, isDefault: true);

        await _service.DeactivateAccountAsync(1, Me);

        account.IsActive.Should().BeFalse();
        account.IsDefault.Should().BeFalse();
        _accounts.Verify(a => a.UpdateAsync(account), Times.Once);
    }

    [Test]
    public async Task Deactivate_SomeoneElsesAccount_IsRefused()
    {
        var theirs = Existing(1, owner: Guid.NewGuid());

        var act = () => _service.DeactivateAccountAsync(1, Me);

        await act.Should().ThrowAsync<EntityNotFoundException>();
        theirs.IsActive.Should().BeTrue();
    }

    [Test]
    public async Task UpdateBalance_OnlyForMyAccount()
    {
        Existing(1);
        Existing(2, owner: Guid.NewGuid());

        await _service.UpdateAccountBalanceAsync(1, 50m, Me);
        var act = () => _service.UpdateAccountBalanceAsync(2, 50m, Me);

        await act.Should().ThrowAsync<EntityNotFoundException>();
        _accounts.Verify(a => a.UpdateBalanceAsync(1, 50m), Times.Once);
        _accounts.Verify(a => a.UpdateBalanceAsync(2, It.IsAny<decimal>()), Times.Never);
    }

    [Test]
    public async Task Delete_SettlesIntoTheChosenAccount()
    {
        Existing(1);
        Existing(2);
        _transfers.Setup(t => t.DeleteAccountWithTransferAsync(1, 2, Me)).ReturnsAsync(new TransferResult { Success = true });

        (await _service.DeleteAccountAsync(1, 2, Me)).Should().BeTrue();
    }

    [Test]
    public async Task Delete_SomeoneElsesAccount_IsNotFound()
    {
        Existing(1, owner: Guid.NewGuid());
        Existing(2);

        var act = () => _service.DeleteAccountAsync(1, 2, Me);

        await act.Should().ThrowAsync<EntityNotFoundException>();
        _transfers.VerifyNoOtherCalls();
    }

    [Test]
    public async Task Delete_IntoSomeoneElsesAccount_IsRefused()
    {
        Existing(1);
        Existing(2, owner: Guid.NewGuid());

        var act = () => _service.DeleteAccountAsync(1, 2, Me);

        await act.Should().ThrowAsync<ValidationException>();
        _transfers.VerifyNoOtherCalls();
    }

    [Test]
    public async Task Delete_IntoItself_IsRefused()
    {
        Existing(1);

        var act = () => _service.DeleteAccountAsync(1, 1, Me);

        await act.Should().ThrowAsync<ValidationException>().WithMessage("*same account*");
    }

    [Test]
    public async Task Delete_TransferRefused_SaysWhy()
    {
        Existing(1);
        Existing(2);
        _transfers.Setup(t => t.DeleteAccountWithTransferAsync(1, 2, Me))
            .ReturnsAsync(new TransferResult { Success = false, Message = "Insufficient funds" });

        var act = () => _service.DeleteAccountAsync(1, 2, Me);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*Insufficient funds");
    }

    [Test]
    public async Task GetAccountWithStats_MapsPreAggregatedRepositoryStats()
    {
        var account = Existing(1);
        var lastDate = new DateTimeOffset(2026, 3, 10, 9, 0, 0, TimeSpan.Zero);
        _accounts.Setup(a => a.GetAccountStatsAsync(Me, 1))
            .ReturnsAsync(new AccountStats(account, 4, 250m, 95m, lastDate));

        var dto = await _service.GetAccountWithStatsAsync(1, Me);

        dto.Should().NotBeNull();
        dto!.TransactionCount.Should().Be(4);
        dto.TotalIncome.Should().Be(250m);
        dto.TotalExpenses.Should().Be(95m);
        dto.LastTransactionDate.Should().Be(lastDate);
    }
}
