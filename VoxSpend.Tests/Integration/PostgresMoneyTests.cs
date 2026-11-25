using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using VoxSpend.Core.Exceptions;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Services;
using VoxSpend.Data;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;
using VoxSpend.Data.Repositories.Implementations;
using VoxSpend.Tests.Helpers;
using VoxSpend.Core.DTOs;

namespace VoxSpend.Tests.Integration;

/// <summary>
/// Runs against a real PostgreSQL database, because the money paths rely on things the InMemory provider
/// can't do: atomic UPDATE ... SET Balance = Balance + x, conditional debits, real transactions and
/// foreign-key errors. Every migration is applied to an empty database first.
///
/// Skipped unless VOXSPEND_TEST_POSTGRES holds a connection string to a database the tests may wipe, e.g.
///   VOXSPEND_TEST_POSTGRES="Host=localhost;Database=voxspend_it;Username=postgres;Password=..." dotnet test VoxSpend.Tests
/// </summary>
[TestFixture, Category("Postgres"), NonParallelizable]
public class PostgresMoneyTests : TestBase
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("VOXSPEND_TEST_POSTGRES");
    private Guid _userId;

    private static AppDbContext NewContext() => new(
        new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(ConnectionString, o => o.EnableRetryOnFailure(3))
            .Options,
        new Mock<IHttpContextAccessor>().Object);

    [OneTimeSetUp]
    public void MigrateEmptyDatabase()
    {
        if (string.IsNullOrEmpty(ConnectionString))
            Assert.Ignore("VOXSPEND_TEST_POSTGRES is not set");

        using var db = NewContext();
        db.Database.EnsureDeleted();
        db.Database.Migrate();
    }

    [SetUp]
    public override void Setup()
    {
        base.Setup();
        _userId = Guid.NewGuid();
        using var db = NewContext();
        db.Users.Add(new User { Id = _userId, Email = $"{_userId}@example.com", Username = _userId.ToString(), PasswordHash = "x" });
        db.SaveChanges();
    }

    private int AddAccount(decimal balance, CurrencyCode currency = CurrencyCode.MYR, string name = "Wallet")
    {
        using var db = NewContext();
        var account = new Account { Name = name, UserId = _userId, Balance = balance, Currency = currency, IsActive = true };
        db.Accounts.Add(account);
        db.SaveChanges();
        return account.Id;
    }

    private static decimal BalanceOf(int accountId)
    {
        using var db = NewContext();
        return db.Accounts.AsNoTracking().Single(a => a.Id == accountId).Balance;
    }

    [Test]
    public async Task AdjustBalance_ConcurrentRequests_LoseNoUpdates()
    {
        var id = AddAccount(100m);

        await Task.WhenAll(Enumerable.Range(0, 25).Select(async _ =>
        {
            await using var db = NewContext();
            await new AccountRepository(db).AdjustBalanceAsync(id, -1m);
        }));

        BalanceOf(id).Should().Be(75m);
    }

    [Test]
    public async Task TryDebit_ConcurrentRequests_NeverOverdraw()
    {
        var id = AddAccount(100m);

        var results = await Task.WhenAll(Enumerable.Range(0, 10).Select(async _ =>
        {
            await using var db = NewContext();
            return await new AccountRepository(db).TryDebitAsync(id, 30m);
        }));

        results.Count(ok => ok).Should().Be(3);
        BalanceOf(id).Should().Be(10m);
    }

    [Test]
    public async Task AdjustBalance_ThenSavingTheTrackedAccount_DoesNotWriteBackAStaleBalance()
    {
        var id = AddAccount(100m);
        await using var db = NewContext();
        var repo = new AccountRepository(db);
        var account = (await repo.GetByIdAsync(id))!;          // tracked with Balance = 100

        await using (var other = NewContext())
            await new AccountRepository(other).AdjustBalanceAsync(id, 50m);   // concurrent request: 150
        await repo.AdjustBalanceAsync(id, -30m);                             // ours: 120

        account.Balance.Should().Be(120m);
        account.Name = "Renamed";
        await repo.UpdateAsync(account);                                     // marks every column modified

        BalanceOf(id).Should().Be(120m);
    }

    [Test]
    public async Task CrossCurrencyTransfer_ThenDeletingALeg_RestoresBothBalancesExactly()
    {
        var usd = AddAccount(1000m, CurrencyCode.USD, "USD");
        var myr = AddAccount(50m, CurrencyCode.MYR, "MYR");
        await using var db = NewContext();
        var rates = new Mock<ICurrencyRateService>();
        rates.Setup(r => r.GetExchangeRateAsync("USD", "MYR")).ReturnsAsync(4.5m);
        var cache = new MemoryCacheService(new MemoryCache(new MemoryCacheOptions()), NullLogger<MemoryCacheService>.Instance);
        var categories = new CategoryService(new CategoryRepository(db), Mapper, cache);
        var transfers = new TransferService(new AccountRepository(db), new TransactionRepository(db), rates.Object, categories, NullLogger<TransferService>.Instance);
        var accounts = new AccountService(new AccountRepository(db), new TransactionRepository(db), transfers, Mapper);
        var transactions = new TransactionService(new TransactionRepository(db), categories,
            new TagService(db, Mapper, NullLogger<TagService>.Instance), new AccountBalanceService(accounts, new AccountRepository(db)), Mapper);

        var result = await transfers.TransferTransactionsAsync(new TransferRequest { UserId = _userId, FromAccountId = usd, ToAccountId = myr, Amount = 100m });
        result.Success.Should().BeTrue(result.Message);
        BalanceOf(usd).Should().Be(900m);
        BalanceOf(myr).Should().Be(500m);

        var incomingLeg = db.Transactions.AsNoTracking().Single(t => t.AccountId == myr);
        await transactions.DeleteTransactionAsync(incomingLeg.Id, _userId);

        BalanceOf(usd).Should().Be(1000m);
        BalanceOf(myr).Should().Be(50m, "regression: used to subtract the 100 USD figure from the MYR account");
        db.Transactions.AsNoTracking().Count(t => t.UserId == _userId).Should().Be(0);
    }

    [Test]
    public async Task DeleteAccount_NegativeBalance_SettlesAndDeactivatesInOneTransaction()
    {
        var card = AddAccount(-80m, name: "Card");
        var wallet = AddAccount(500m);
        await using var db = NewContext();
        var cache = new MemoryCacheService(new MemoryCache(new MemoryCacheOptions()), NullLogger<MemoryCacheService>.Instance);
        var transfers = new TransferService(new AccountRepository(db), new TransactionRepository(db),
            new Mock<ICurrencyRateService>().Object, new CategoryService(new CategoryRepository(db), Mapper, cache), NullLogger<TransferService>.Instance);

        var result = await transfers.DeleteAccountWithTransferAsync(card, wallet, _userId);

        result.Success.Should().BeTrue(result.Message);
        BalanceOf(card).Should().Be(0m);
        BalanceOf(wallet).Should().Be(420m);
        db.Accounts.AsNoTracking().Single(a => a.Id == card).IsActive.Should().BeFalse();
    }

    [Test]
    public async Task Category_InUseOrDuplicateName_GivesAValidationError()
    {
        var wallet = AddAccount(0m);
        await using var db = NewContext();
        var cache = new MemoryCacheService(new MemoryCache(new MemoryCacheOptions()), NullLogger<MemoryCacheService>.Instance);
        var categories = new CategoryService(new CategoryRepository(db), Mapper, cache);

        var created = await categories.CreateCategoryAsync(new CategoryDto { Name = "Coffee", Icon = "c", Color = "#000", Description = "" }, _userId);
        var duplicate = () => categories.CreateCategoryAsync(new CategoryDto { Name = "coffee ", Icon = "c", Color = "#000", Description = "" }, _userId);
        await duplicate.Should().ThrowAsync<ValidationException>();

        db.Transactions.Add(new Transaction
        {
            UserId = _userId, AccountId = wallet, CategoryId = created.Id, Description = "latte", Amount = 5m,
            Currency = CurrencyCode.MYR, Type = TransactionType.Expense, TransactionDate = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync();

        var delete = () => categories.DeleteCategoryAsync(created.Id, _userId);
        await delete.Should().ThrowAsync<ValidationException>().WithMessage("*still used by transactions*");
    }
}
