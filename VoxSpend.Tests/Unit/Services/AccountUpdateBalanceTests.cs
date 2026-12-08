using FluentAssertions;
using Microsoft.EntityFrameworkCore;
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
/// Editing an account must not write back a balance the edit form loaded earlier: between opening the form
/// and saving it, a transaction or transfer may have moved the balance.
/// </summary>
[TestFixture]
public class AccountUpdateBalanceTests : TestBase
{
    private string _databaseName = null!;
    private Guid _userId;
    private int _accountId;

    [SetUp]
    public override void Setup()
    {
        base.Setup();
        _databaseName = Guid.NewGuid().ToString();
        _userId = Guid.NewGuid();
        using var db = CreateInMemoryDbContext(_databaseName);
        var account = new Account
        {
            Name = "Wallet", UserId = _userId, Balance = 100m, Currency = CurrencyCode.USD, IsActive = true,
            Icon = "wallet", Color = "#6366f1",
        };
        db.Accounts.Add(account);
        db.SaveChanges();
        _accountId = account.Id;
    }

    private AccountService CreateService(AppDbContext db) => new(
        new AccountRepository(db),
        new TransactionRepository(db),
        new Mock<ITransferService>().Object);

    private UpdateAccountDto Edit(string name, decimal? balance) => new()
    {
        Name = name, Type = AccountType.Checking, Balance = balance, Currency = CurrencyCode.USD,
        Icon = "wallet", Color = "#6366f1", IsActive = true,
    };

    private decimal StoredBalance()
    {
        using var db = CreateInMemoryDbContext(_databaseName);
        return db.Accounts.AsNoTracking().Single(a => a.Id == _accountId).Balance;
    }

    private async Task SpendElsewhereAsync(decimal amount)
    {
        await using var other = CreateInMemoryDbContext(_databaseName);
        await new AccountRepository(other).AdjustBalanceAsync(_accountId, -amount);
    }

    [Test]
    public async Task UpdateAccount_WithoutBalance_KeepsTheStoredBalance()
    {
        // The form was opened at 100; a 10 expense was saved before the user renamed the account.
        await SpendElsewhereAsync(10m);
        await using var db = CreateInMemoryDbContext(_databaseName);

        var updated = await CreateService(db).UpdateAccountAsync(_accountId, Edit("Daily wallet", balance: null), _userId);

        updated.Name.Should().Be("Daily wallet");
        StoredBalance().Should().Be(90m);
    }

    [Test]
    public async Task UpdateAccount_WithCorrectedBalance_SetsIt()
    {
        await using var db = CreateInMemoryDbContext(_databaseName);

        var updated = await CreateService(db).UpdateAccountAsync(_accountId, Edit("Wallet", balance: -25.50m), _userId);

        updated.Balance.Should().Be(-25.50m);
        StoredBalance().Should().Be(-25.50m);
    }

    [Test]
    public async Task UpdateAccount_SameBalanceAsStored_ChangesNothingElse()
    {
        await using var db = CreateInMemoryDbContext(_databaseName);

        var updated = await CreateService(db).UpdateAccountAsync(_accountId, Edit("Wallet", balance: 100m), _userId);

        updated.Balance.Should().Be(100m);
        StoredBalance().Should().Be(100m);
    }

    [Test]
    public async Task RepositoryUpdate_OfAnAccountLoadedBeforeABalanceChange_DoesNotWriteTheOldBalance()
    {
        await using var db = CreateInMemoryDbContext(_databaseName);
        var repository = new AccountRepository(db);
        var loaded = await repository.GetByIdAsync(_accountId);

        await SpendElsewhereAsync(30m);
        loaded!.Name = "Renamed";
        await repository.UpdateAsync(loaded);

        StoredBalance().Should().Be(70m);
        await using var check = CreateInMemoryDbContext(_databaseName);
        check.Accounts.AsNoTracking().Single(a => a.Id == _accountId).Name.Should().Be("Renamed");
    }
}
