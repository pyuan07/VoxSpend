using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Moq;
using VoxSpend.Data;

namespace VoxSpend.Tests.Unit.Seeding;

[TestFixture]
public class SeedDataTests
{
    [Test]
    public async Task SeedDemoDataAsync_StoresPositiveAmounts_LikeTheApi()
    {
        await using var db = await CreateDatabaseAsync();

        await SeedData.SeedDemoDataAsync(db, "hash");

        // The transaction type gives the direction; a negative expense would turn the
        // dashboard's net income and category percentages upside down.
        db.Transactions.Should().NotBeEmpty();
        db.Transactions.Should().OnlyContain(t => t.Amount > 0);
        db.RecurringTransactions.Should().OnlyContain(r => r.Amount > 0);
    }

    [Test]
    public async Task SeedDemoDataAsync_UsesOnlyTheBuiltInCategories()
    {
        await using var db = await CreateDatabaseAsync();

        await SeedData.SeedDemoDataAsync(db, "hash");

        // Own copies would show up under "Your categories" with icons the app can't draw
        db.Categories.Should().OnlyContain(c => c.UserId == null);
        var builtInIds = db.Categories.Select(c => c.Id).ToHashSet();
        db.Transactions.Should().OnlyContain(t => builtInIds.Contains(t.CategoryId));
        db.RecurringTransactions.Should().OnlyContain(r => builtInIds.Contains(r.CategoryId));
    }

    [Test]
    public async Task SeedDemoDataAsync_AccountBalanceIncludesTheDemoTransactions()
    {
        await using var db = await CreateDatabaseAsync();

        await SeedData.SeedDemoDataAsync(db, "hash");

        var account = db.Accounts.Single();
        var net = db.Transactions.Sum(t => t.Type == VoxSpend.Data.Enums.TransactionType.Income ? t.Amount : -t.Amount);
        account.Balance.Should().Be(5000m + net);
    }

    [Test]
    public async Task SeedDemoDataAsync_DemoUserSkipsOnboarding()
    {
        await using var db = await CreateDatabaseAsync();

        await SeedData.SeedDemoDataAsync(db, "hash");

        // Signing in as the demo user should open the dashboard with its data, not first-run setup
        db.Users.Single().OnboardingCompletedAt.Should().NotBeNull();
    }

    /// <summary>An in-memory database with the model's seed data (the built-in categories).</summary>
    private static async Task<AppDbContext> CreateDatabaseAsync()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        var db = new AppDbContext(options, Mock.Of<IHttpContextAccessor>());
        await db.Database.EnsureCreatedAsync();
        return db;
    }
}
