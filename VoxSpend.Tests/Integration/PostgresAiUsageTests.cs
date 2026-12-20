using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using VoxSpend.Data;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Repositories.Implementations;
using VoxSpend.Tests.Helpers;

namespace VoxSpend.Tests.Integration;

/// <summary>
/// The daily AI limit relies on one atomic INSERT ... ON CONFLICT DO UPDATE ... WHERE "Count" &lt; limit,
/// which the InMemory provider can't run. Skipped unless VOXSPEND_TEST_POSTGRES is set (see PostgresMoneyTests).
/// </summary>
[TestFixture, Category("Postgres"), NonParallelizable]
public class PostgresAiUsageTests : TestBase
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("VOXSPEND_TEST_POSTGRES");
    private static readonly DateOnly Today = new(2026, 12, 20);
    private Guid _userId;

    private static AppDbContext NewContext() => new(
        new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(ConnectionString, o => o.EnableRetryOnFailure(3))
            .Options);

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

    private async Task<bool> TryIncrementAsync(DateOnly day, int limit)
    {
        await using var db = NewContext();
        return await new AiDailyUsageRepository(db).TryIncrementAsync(_userId, day, limit);
    }

    private async Task<int> CountAsync(DateOnly day)
    {
        await using var db = NewContext();
        return await new AiDailyUsageRepository(db).GetCountAsync(_userId, day);
    }

    [Test]
    public async Task TryIncrement_ConcurrentRequests_NeverGoOverTheLimit()
    {
        var results = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => TryIncrementAsync(Today, 5)));

        results.Count(ok => ok).Should().Be(5);
        (await CountAsync(Today)).Should().Be(5);
    }

    [Test]
    public async Task Decrement_GivesOneBack_AndNeverGoesBelowZero()
    {
        await TryIncrementAsync(Today, 5);

        for (var i = 0; i < 3; i++)
        {
            await using var db = NewContext();
            await new AiDailyUsageRepository(db).DecrementAsync(_userId, Today);
        }

        (await CountAsync(Today)).Should().Be(0);
    }

    [Test]
    public async Task TryIncrement_NewDay_StartsAtOneAndDropsOlderRows()
    {
        await TryIncrementAsync(Today, 1);

        (await TryIncrementAsync(Today.AddDays(1), 1)).Should().BeTrue();

        await using var db = NewContext();
        (await db.AiDailyUsages.Where(u => u.UserId == _userId).Select(u => u.UsageDate).ToListAsync())
            .Should().Equal(Today.AddDays(1));
    }

    [Test]
    public async Task DeletingTheUser_DeletesTheirCounts()
    {
        await TryIncrementAsync(Today, 5);

        await using var db = NewContext();
        await db.Users.Where(u => u.Id == _userId).ExecuteDeleteAsync();

        (await db.AiDailyUsages.CountAsync(u => u.UserId == _userId)).Should().Be(0);
    }
}
