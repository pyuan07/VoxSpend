using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Moq;
using VoxSpend.Data;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Repositories.Implementations;
using VoxSpend.Tests.Helpers;

namespace VoxSpend.Tests.Integration;

/// <summary>
/// Exercises the relational <c>ExecuteUpdateAsync</c> batch deactivation + insert path in
/// <see cref="ExchangeRateRepository"/> against real PostgreSQL (InMemory uses the fallback loop).
/// Skipped unless VOXSPEND_TEST_POSTGRES is set (see <see cref="PostgresMoneyTests"/>).
/// </summary>
[TestFixture, Category("Postgres"), NonParallelizable]
public class PostgresExchangeRateTests : TestBase
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("VOXSPEND_TEST_POSTGRES");

    private static AppDbContext NewContext() => new(
        new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(ConnectionString, o => o.EnableRetryOnFailure(3))
            .Options,
        new Mock<IHttpContextAccessor>().Object);

    [OneTimeSetUp]
    public void MigrateDatabase()
    {
        if (string.IsNullOrEmpty(ConnectionString))
            Assert.Ignore("VOXSPEND_TEST_POSTGRES is not set");

        using var db = NewContext();
        db.Database.EnsureDeleted();
        db.Database.Migrate();
    }

    [Test]
    public async Task ReplaceActiveRatesAsync_DeactivatesOldActiveRowsAndInsertsNewBatchInPostgres()
    {
        var source = $"pg-test-{Guid.NewGuid():N}";
        var day1 = new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);
        var day2 = new DateTimeOffset(2026, 12, 2, 0, 0, 0, TimeSpan.Zero);

        await using var db = NewContext();
        try
        {
            db.ExchangeRates.Add(new ExchangeRate
            {
                FromCurrency = "USD",
                ToCurrency = "MYR",
                Rate = 4.40m,
                FetchedAt = day1,
                Source = source,
                IsActive = true,
                CreatedAt = day1,
                UpdatedAt = day1,
            });
            await db.SaveChangesAsync();

            var repo = new ExchangeRateRepository(db);
            (await repo.GetLatestActiveRateAsync("usd", "myr"))!.Rate.Should().Be(4.40m);
            (await repo.GetLatestActiveFetchedAtAsync()).Should().Be(day1);

            await repo.ReplaceActiveRatesAsync(new[]
            {
                new ExchangeRate
                {
                    FromCurrency = "USD",
                    ToCurrency = "MYR",
                    Rate = 4.45m,
                    FetchedAt = day2,
                    Source = source,
                    IsActive = true,
                    CreatedAt = day2,
                    UpdatedAt = day2,
                }
            }, day2);

            (await repo.GetLatestActiveRateAsync("USD", "MYR"))!.Rate.Should().Be(4.45m);
            (await repo.GetLatestActiveFetchedAtAsync()).Should().Be(day2);

            var allRows = await db.ExchangeRates.AsNoTracking()
                .Where(r => r.Source == source)
                .OrderBy(r => r.FetchedAt)
                .ToListAsync();
            allRows.Should().HaveCount(2);
            allRows[0].IsActive.Should().BeFalse();
            allRows[1].IsActive.Should().BeTrue();
        }
        finally
        {
            await db.ExchangeRates.Where(r => r.Source == source).ExecuteDeleteAsync();
        }
    }
}
