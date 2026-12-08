using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Moq;
using VoxSpend.Core.Dtos;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Services;
using VoxSpend.Data;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;
using VoxSpend.Data.Interfaces.Repositories;
using VoxSpend.Tests.Helpers;

namespace VoxSpend.Tests.Integration;

/// <summary>
/// The report groups by a CASE over month boundaries in SQL, which the InMemory provider evaluates
/// client-side, so this checks that Npgsql translates and sums it the same way.
/// Skipped unless VOXSPEND_TEST_POSTGRES is set (see <see cref="PostgresMoneyTests"/>).
/// </summary>
[TestFixture, Category("Postgres"), NonParallelizable]
public class PostgresReportTests : TestBase
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("VOXSPEND_TEST_POSTGRES");

    private static AppDbContext NewContext() => new(
        new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(ConnectionString).Options,
        new Mock<IHttpContextAccessor>().Object);

    [OneTimeSetUp]
    public void MigrateDatabase()
    {
        if (string.IsNullOrEmpty(ConnectionString))
            Assert.Ignore("VOXSPEND_TEST_POSTGRES is not set");

        using var db = NewContext();
        db.Database.Migrate();
    }

    [Test]
    public async Task GetReportAsync_GroupsByLocalMonthAndConvertsCurrencyInTheDatabase()
    {
        var userId = Guid.NewGuid();
        await using var db = NewContext();
        var user = new User
        {
            Id = userId, Email = $"{userId}@example.com", Username = userId.ToString(), PasswordHash = "x",
            DefaultCurrency = CurrencyCode.USD
        };
        var account = new Account { Name = "Wallet", UserId = userId, Currency = CurrencyCode.USD, IsActive = true };
        var food = new Category { Name = $"Food {userId}", Color = "#f00", Icon = "f", Description = "", Type = TransactionType.Expense, UserId = userId };
        db.AddRange(user, account, food);
        await db.SaveChangesAsync();

        // Asia/Shanghai is UTC+8: 31 Jan 17:00 UTC is 1 Feb locally.
        db.Transactions.AddRange(
            NewExpense(userId, account.Id, food.Id, 10m, CurrencyCode.USD, new DateTimeOffset(2026, 1, 10, 0, 0, 0, TimeSpan.Zero)),
            NewExpense(userId, account.Id, food.Id, 100m, CurrencyCode.CNY, new DateTimeOffset(2026, 1, 31, 17, 0, 0, TimeSpan.Zero)),
            NewExpense(userId, account.Id, food.Id, 5m, CurrencyCode.USD, new DateTimeOffset(2026, 2, 2, 0, 0, 0, TimeSpan.Zero)));
        await db.SaveChangesAsync();

        var repository = new Mock<ITransactionRepository>();
        repository.Setup(r => r.GetQueryable()).Returns(() => db.Transactions);
        var users = new Mock<IUserService>();
        users.Setup(u => u.GetUserByIdAsync(userId)).ReturnsAsync(user);
        var rates = new Mock<ICurrencyRateService>(MockBehavior.Strict);
        // Each month converts at its last day's rate; only February has a CNY expense.
        rates.Setup(r => r.GetRateOnAsync("CNY", "USD", new DateOnly(2026, 2, 28)))
            .ReturnsAsync(new VoxSpend.Core.Models.RateQuote(0.14m, new DateTimeOffset(2026, 2, 28, 0, 0, 0, TimeSpan.Zero)));
        var service = new TransactionAnalyticsService(repository.Object, users.Object, rates.Object);

        var report = await service.GetReportAsync(userId,
            new ReportQuery(new DateOnly(2026, 1, 1), new DateOnly(2026, 3, 31), TimeZoneId: "Asia/Shanghai"));

        report.TotalExpenses.Should().Be(29m);
        report.TransactionCount.Should().Be(3);
        report.Months.Select(m => m.TotalExpenses).Should().Equal(10m, 19m, 0m);
        report.ExpenseCategories.Should().ContainSingle().Which.TransactionCount.Should().Be(3);
    }

    private static Transaction NewExpense(Guid userId, int accountId, int categoryId, decimal amount, CurrencyCode currency, DateTimeOffset date)
        => new()
        {
            UserId = userId, AccountId = accountId, CategoryId = categoryId, Description = "test",
            Amount = amount, Currency = currency, Type = TransactionType.Expense, TransactionDate = date
        };
}
