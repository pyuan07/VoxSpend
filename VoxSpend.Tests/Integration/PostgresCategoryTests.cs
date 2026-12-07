using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using VoxSpend.Core.Exceptions;
using VoxSpend.Core.Services;
using VoxSpend.Data;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;
using VoxSpend.Data.Repositories.Implementations;
using VoxSpend.Tests.Helpers;

namespace VoxSpend.Tests.Integration;

/// <summary>
/// Deleting a category with "move to" against real PostgreSQL: the reassignment uses ExecuteUpdate and runs in one
/// database transaction with the delete, and the transactions table has ON DELETE RESTRICT, none of which the
/// InMemory provider exercises. Skipped unless VOXSPEND_TEST_POSTGRES is set (see PostgresMoneyTests).
/// </summary>
[TestFixture, Category("Postgres"), NonParallelizable]
public class PostgresCategoryTests : TestBase
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("VOXSPEND_TEST_POSTGRES");
    private const int FoodAndDining = 101;   // seeded system expense category
    private const int Salary = 201;          // seeded system income category
    private Guid _userId;
    private Guid _otherUserId;
    private int _accountId;

    private static AppDbContext NewContext() => new(
        new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(ConnectionString, o => o.EnableRetryOnFailure(3))
            .Options,
        new Mock<IHttpContextAccessor>().Object);

    private static CategoryService NewService(AppDbContext db) => new(
        new CategoryRepository(db),
        new MemoryCacheService(new MemoryCache(new MemoryCacheOptions()), NullLogger<MemoryCacheService>.Instance));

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
        _otherUserId = Guid.NewGuid();
        using var db = NewContext();
        foreach (var id in new[] { _userId, _otherUserId })
            db.Users.Add(new User { Id = id, Email = $"{id}@example.com", Username = id.ToString(), PasswordHash = "x" });
        var account = new Account { Name = "Wallet", UserId = _userId, Balance = 0m, Currency = CurrencyCode.MYR, IsActive = true };
        db.Accounts.Add(account);
        db.SaveChanges();
        _accountId = account.Id;
    }

    private int AddCategory(string name, TransactionType type = TransactionType.Expense)
    {
        using var db = NewContext();
        var category = new Category { Name = name, Icon = "coffee", Color = "#000000", Type = type, UserId = _userId };
        db.Categories.Add(category);
        db.SaveChanges();
        return category.Id;
    }

    private void AddUsage(int categoryId)
    {
        using var db = NewContext();
        db.Transactions.Add(new Transaction
        {
            UserId = _userId, Description = "Latte", Amount = 12m, Currency = CurrencyCode.MYR,
            Type = TransactionType.Expense, TransactionDate = DateTimeOffset.UtcNow, CategoryId = categoryId, AccountId = _accountId
        });
        db.RecurringTransactions.Add(new RecurringTransaction
        {
            UserId = _userId, Name = "Coffee club", Description = "Monthly", Amount = 30m, Currency = CurrencyCode.MYR,
            CategoryId = categoryId, AccountId = _accountId, StartDate = DateTimeOffset.UtcNow
        });
        db.Budgets.Add(new Budget { UserId = _userId, CategoryId = categoryId, Amount = 200m, StartDate = DateTime.UtcNow.Date });
        db.SaveChanges();
    }

    [Test]
    public async Task DeleteWithMoveTo_ReassignsEverythingAndDeletesInOneTransaction()
    {
        var coffee = AddCategory("Coffee");
        AddUsage(coffee);

        await using (var db = NewContext())
            (await NewService(db).DeleteCategoryAsync(coffee, _userId, moveToCategoryId: FoodAndDining)).Should().BeTrue();

        await using var check = NewContext();
        (await check.Categories.AnyAsync(c => c.Id == coffee)).Should().BeFalse();
        (await check.Transactions.Where(t => t.UserId == _userId).Select(t => t.CategoryId).SingleAsync()).Should().Be(FoodAndDining);
        (await check.RecurringTransactions.Where(r => r.UserId == _userId).Select(r => r.CategoryId).SingleAsync()).Should().Be(FoodAndDining);
        (await check.Budgets.Where(b => b.UserId == _userId).Select(b => b.CategoryId).SingleAsync()).Should().Be(FoodAndDining);
    }

    [Test]
    public async Task DeleteWithoutMoveTo_UsedCategory_IsRefusedAndKeepsEverything()
    {
        var coffee = AddCategory("Coffee");
        AddUsage(coffee);

        await using (var db = NewContext())
        {
            var act = () => NewService(db).DeleteCategoryAsync(coffee, _userId);
            await act.Should().ThrowAsync<ValidationException>();
        }

        await using var check = NewContext();
        (await check.Categories.AnyAsync(c => c.Id == coffee)).Should().BeTrue();
        (await check.Transactions.CountAsync(t => t.CategoryId == coffee)).Should().Be(1);
    }

    [Test]
    public async Task DeleteWithMoveTo_OtherType_IsRefusedBeforeAnythingMoves()
    {
        var coffee = AddCategory("Coffee");
        AddUsage(coffee);

        await using (var db = NewContext())
        {
            var act = () => NewService(db).DeleteCategoryAsync(coffee, _userId, moveToCategoryId: Salary);
            await act.Should().ThrowAsync<ValidationException>();
        }

        await using var check = NewContext();
        (await check.Transactions.CountAsync(t => t.CategoryId == coffee)).Should().Be(1);
    }

    [Test]
    public async Task Usage_CountsOnlyTheUsersOwnRowsInSharedCategories()
    {
        AddUsage(FoodAndDining);
        await using (var other = NewContext())
        {
            var otherAccount = new Account { Name = "W", UserId = _otherUserId, Currency = CurrencyCode.MYR, IsActive = true };
            other.Accounts.Add(otherAccount);
            await other.SaveChangesAsync();
            other.Transactions.Add(new Transaction
            {
                UserId = _otherUserId, Description = "x", Amount = 1m, Currency = CurrencyCode.MYR,
                Type = TransactionType.Expense, TransactionDate = DateTimeOffset.UtcNow, CategoryId = FoodAndDining, AccountId = otherAccount.Id
            });
            other.Budgets.Add(new Budget
            {
                UserId = _otherUserId, CategoryId = FoodAndDining, Amount = 150m, StartDate = DateTime.UtcNow.Date
            });
            await other.SaveChangesAsync();
        }

        await using var db = NewContext();
        var food = (await NewService(db).GetCategoriesWithUsageAsync(_userId)).Single(c => c.Id == FoodAndDining);

        food.TransactionCount.Should().Be(1);
        food.RecurringTransactionCount.Should().Be(1);
        food.BudgetCount.Should().Be(1);
        food.TypeLocked.Should().BeTrue();
    }

    [Test]
    public async Task DeleteWithoutMoveTo_BudgetOnlyCategory_IsRefusedAndKeepsBudget()
    {
        var coffee = AddCategory("Coffee");
        await using (var db = NewContext())
        {
            db.Budgets.Add(new Budget { UserId = _userId, CategoryId = coffee, Amount = 200m, StartDate = DateTime.UtcNow.Date });
            await db.SaveChangesAsync();
        }

        await using (var db = NewContext())
        {
            var act = () => NewService(db).DeleteCategoryAsync(coffee, _userId);
            await act.Should().ThrowAsync<ValidationException>();
        }

        await using var check = NewContext();
        (await check.Categories.AnyAsync(c => c.Id == coffee)).Should().BeTrue();
        (await check.Budgets.CountAsync(b => b.CategoryId == coffee && b.UserId == _userId)).Should().Be(1);
    }

    [Test]
    public async Task DeleteWithMoveTo_BudgetOnlyCategory_MovesBudgetThenDeletes()
    {
        var coffee = AddCategory("Coffee");
        await using (var db = NewContext())
        {
            db.Budgets.Add(new Budget { UserId = _userId, CategoryId = coffee, Amount = 200m, StartDate = DateTime.UtcNow.Date });
            await db.SaveChangesAsync();
        }

        await using (var db = NewContext())
            (await NewService(db).DeleteCategoryAsync(coffee, _userId, moveToCategoryId: FoodAndDining)).Should().BeTrue();

        await using var check = NewContext();
        (await check.Categories.AnyAsync(c => c.Id == coffee)).Should().BeFalse();
        (await check.Budgets.Where(b => b.UserId == _userId).Select(b => b.CategoryId).SingleAsync()).Should().Be(FoodAndDining);
    }

    [Test]
    public async Task SeededSystemCategories_KeepTheirLucideIconNames()
    {
        await using var db = NewContext();
        var icons = await db.Categories.Where(c => c.IsSystem).ToDictionaryAsync(c => c.Id, c => c.Icon);

        icons[FoodAndDining].Should().Be("utensils");
        icons[Salary].Should().Be("briefcase-business");
    }
}
