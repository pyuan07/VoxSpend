using FluentAssertions;
using Moq;
using VoxSpend.Core.DTOs;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Services;
using VoxSpend.Data;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;
using VoxSpend.Data.Interfaces.Repositories;
using VoxSpend.Tests.Helpers;

namespace VoxSpend.Tests.Unit.Services;

[TestFixture]
public class TransactionAnalyticsReportTests : TestBase
{
    private const string Shanghai = "Asia/Shanghai"; // UTC+8, no DST

    private AppDbContext _db = null!;
    private Mock<ICurrencyRateService> _currencyRates = null!;
    private TransactionAnalyticsService _service = null!;
    private Guid _userId;
    private Category _food = null!;
    private Category _rent = null!;
    private Category _salary = null!;
    private Account _wallet = null!;
    private Account _bank = null!;
    private long _nextId = 1;

    [SetUp]
    public override void Setup()
    {
        base.Setup();
        _db = CreateInMemoryDbContext();
        _userId = Guid.NewGuid();

        _food = AddCategory(1, "Food", "#ff0000", TransactionType.Expense);
        _rent = AddCategory(2, "Rent", "#00ff00", TransactionType.Expense);
        _salary = AddCategory(3, "Salary", "#0000ff", TransactionType.Income);
        _wallet = AddAccount(1, _userId, "Wallet");
        _bank = AddAccount(2, _userId, "Bank");
        _db.SaveChanges();

        var repository = new Mock<ITransactionRepository>();
        repository.Setup(r => r.GetQueryable()).Returns(() => _db.Transactions);

        var users = new Mock<IUserService>();
        users.Setup(u => u.GetUserByIdAsync(_userId)).ReturnsAsync(new User
        {
            Id = _userId,
            Email = "report@example.test",
            Username = "report-user",
            PasswordHash = "x",
            DefaultCurrency = CurrencyCode.USD
        });

        _currencyRates = new Mock<ICurrencyRateService>(MockBehavior.Strict);
        // No dated rates unless a test adds them: the latest-rate setups below apply
        _currencyRates.Setup(c => c.GetRateOnAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<DateOnly>()))
            .ReturnsAsync((VoxSpend.Core.Models.RateQuote?)null);
        _service = new TransactionAnalyticsService(repository.Object, users.Object, _currencyRates.Object);
    }

    [TearDown]
    public override void TearDown()
    {
        _db.Dispose();
        base.TearDown();
    }

    [Test]
    public async Task GetReportAsync_UsesLocalMidnightsOfTheUsersTimeZoneAsBoundaries()
    {
        // Shanghai is UTC+8, so 1 March local starts at 28 Feb 16:00 UTC and 31 March ends before 31 March 16:00 UTC.
        AddTransaction(10m, Utc(2026, 2, 28, 15, 59), TransactionType.Expense); // 28 Feb 23:59 local - before
        AddTransaction(20m, Utc(2026, 2, 28, 16, 0), TransactionType.Expense);  // 1 Mar 00:00 local - first instant
        AddTransaction(30m, Utc(2026, 3, 31, 15, 59), TransactionType.Expense); // 31 Mar 23:59 local - last minute
        AddTransaction(40m, Utc(2026, 3, 31, 16, 0), TransactionType.Expense);  // 1 Apr 00:00 local - after
        await _db.SaveChangesAsync();

        var report = await _service.GetReportAsync(_userId,
            new ReportQuery(new DateOnly(2026, 3, 1), new DateOnly(2026, 3, 31), TimeZoneId: Shanghai));

        report.TransactionCount.Should().Be(2);
        report.TotalExpenses.Should().Be(50m);
        report.Months.Should().ContainSingle()
            .Which.Should().BeEquivalentTo(new { Year = 2026, Month = 3, TotalExpenses = 50m, TransactionCount = 2 });
    }

    [Test]
    public async Task GetReportAsync_AssignsTransactionsToTheLocalMonthAndFillsEmptyMonths()
    {
        AddTransaction(15m, Utc(2026, 1, 31, 17, 0), TransactionType.Expense); // 1 Feb 01:00 local
        AddTransaction(100m, Utc(2026, 1, 20, 2, 0), TransactionType.Income);
        await _db.SaveChangesAsync();

        var report = await _service.GetReportAsync(_userId,
            new ReportQuery(new DateOnly(2026, 1, 15), new DateOnly(2026, 4, 10), TimeZoneId: Shanghai));

        report.Months.Select(m => (m.Year, m.Month)).Should().Equal((2026, 1), (2026, 2), (2026, 3), (2026, 4));
        report.Months[0].TotalIncome.Should().Be(100m);
        report.Months[0].TotalExpenses.Should().Be(0m);
        report.Months[1].TotalExpenses.Should().Be(15m);
        report.Months[2].TransactionCount.Should().Be(0);
        report.Months[3].TransactionCount.Should().Be(0);
    }

    [Test]
    public async Task GetReportAsync_ConvertsAmountsToTheUsersDefaultCurrency()
    {
        AddTransaction(10m, Utc(2026, 5, 3, 4, 0), TransactionType.Expense, _food, currency: CurrencyCode.EUR);
        AddTransaction(30m, Utc(2026, 5, 4, 4, 0), TransactionType.Expense, _rent);
        AddTransaction(1000m, Utc(2026, 5, 5, 4, 0), TransactionType.Income, _salary, currency: CurrencyCode.CNY);
        await _db.SaveChangesAsync();
        _currencyRates.Setup(c => c.GetExchangeRateAsync("EUR", "USD")).ReturnsAsync(1m);
        _currencyRates.Setup(c => c.GetExchangeRateAsync("CNY", "USD")).ReturnsAsync(0.14m);

        var report = await _service.GetReportAsync(_userId,
            new ReportQuery(new DateOnly(2026, 5, 1), new DateOnly(2026, 5, 31)));

        report.Currency.Should().Be("USD");
        report.TotalExpenses.Should().Be(40m);
        report.TotalIncome.Should().Be(140m);
        report.NetIncome.Should().Be(100m);
        report.ExpenseCategories.Should().HaveCount(2);
        report.ExpenseCategories[0].Should().BeEquivalentTo(new { CategoryId = _rent.Id, TotalAmount = 30m, Percentage = 75m });
        report.ExpenseCategories[1].Should().BeEquivalentTo(new { CategoryId = _food.Id, TotalAmount = 10m, Percentage = 25m });
    }

    [Test]
    public async Task GetReportAsync_OnlyCountsTheCurrentUsersIncomeAndExpenses()
    {
        var otherUser = Guid.NewGuid();
        AddAccount(3, otherUser, "Other");
        AddTransaction(5m, Utc(2026, 6, 10, 0, 0), TransactionType.Expense);
        AddTransaction(999m, Utc(2026, 6, 10, 0, 0), TransactionType.Expense, userId: otherUser, accountId: 3);
        AddTransaction(50m, Utc(2026, 6, 11, 0, 0), TransactionType.TransferOut);
        AddTransaction(50m, Utc(2026, 6, 11, 0, 0), TransactionType.TransferIn, accountId: _bank.Id);
        await _db.SaveChangesAsync();

        var report = await _service.GetReportAsync(_userId,
            new ReportQuery(new DateOnly(2026, 6, 1), new DateOnly(2026, 6, 30)));

        report.TransactionCount.Should().Be(1);
        report.TotalExpenses.Should().Be(5m);
        report.TotalIncome.Should().Be(0m);
    }

    [Test]
    public async Task GetReportAsync_FiltersByAccountWhenGiven()
    {
        AddTransaction(5m, Utc(2026, 6, 10, 0, 0), TransactionType.Expense, accountId: _wallet.Id);
        AddTransaction(7m, Utc(2026, 6, 10, 0, 0), TransactionType.Expense, accountId: _bank.Id);
        await _db.SaveChangesAsync();

        var report = await _service.GetReportAsync(_userId,
            new ReportQuery(new DateOnly(2026, 6, 1), new DateOnly(2026, 6, 30), AccountId: _bank.Id));

        report.TotalExpenses.Should().Be(7m);
    }

    [Test]
    public async Task GetReportAsync_FallsBackToUtcForUnknownTimeZones()
    {
        AddTransaction(5m, Utc(2026, 6, 30, 23, 30), TransactionType.Expense);
        await _db.SaveChangesAsync();

        var report = await _service.GetReportAsync(_userId,
            new ReportQuery(new DateOnly(2026, 6, 1), new DateOnly(2026, 6, 30), TimeZoneId: "Not/AZone"));

        report.TimeZone.Should().Be(TimeZoneInfo.Utc.Id);
        report.TotalExpenses.Should().Be(5m);
    }

    [Test]
    public async Task GetReportAsync_ReturnsZeroTotalsForAnEmptyPeriod()
    {
        var report = await _service.GetReportAsync(_userId,
            new ReportQuery(new DateOnly(2026, 6, 1), new DateOnly(2026, 6, 30)));

        report.TransactionCount.Should().Be(0);
        report.NetIncome.Should().Be(0m);
        report.ExpenseCategories.Should().BeEmpty();
        report.Months.Should().ContainSingle();
    }

    [Test]
    public async Task GetReportAsync_RejectsAReversedPeriod()
    {
        var act = () => _service.GetReportAsync(_userId,
            new ReportQuery(new DateOnly(2026, 6, 2), new DateOnly(2026, 6, 1)));

        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Test]
    public async Task GetReportAsync_RejectsAPeriodLongerThanTheMaximum()
    {
        var start = new DateOnly(2020, 1, 1);
        var act = () => _service.GetReportAsync(_userId,
            new ReportQuery(start, start.AddDays(TransactionAnalyticsService.MaxReportDays)));

        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Test]
    public async Task GetReportAsync_ConvertsEachMonthAtThatMonthsRate()
    {
        AddTransaction(10m, Utc(2026, 1, 10, 4, 0), TransactionType.Expense, currency: CurrencyCode.EUR);
        AddTransaction(10m, Utc(2026, 2, 10, 4, 0), TransactionType.Expense, currency: CurrencyCode.EUR);
        await _db.SaveChangesAsync();
        _currencyRates.Setup(c => c.GetRateOnAsync("EUR", "USD", new DateOnly(2026, 1, 31)))
            .ReturnsAsync(new VoxSpend.Core.Models.RateQuote(1.1m, Utc(2026, 1, 31, 0, 0)));
        _currencyRates.Setup(c => c.GetRateOnAsync("EUR", "USD", new DateOnly(2026, 2, 28)))
            .ReturnsAsync(new VoxSpend.Core.Models.RateQuote(1.2m, Utc(2026, 2, 28, 0, 0)));

        var report = await _service.GetReportAsync(_userId,
            new ReportQuery(new DateOnly(2026, 1, 1), new DateOnly(2026, 2, 28)));

        report.Months[0].TotalExpenses.Should().Be(11m);
        report.Months[1].TotalExpenses.Should().Be(12m);
    }

    [Test]
    public async Task Dashboard_TotalsOnlyMyTransactionsInThePeriod()
    {
        AddTransaction(30m, Utc(2026, 5, 3, 4, 0), TransactionType.Expense, _food);
        AddTransaction(10m, Utc(2026, 5, 20, 4, 0), TransactionType.Expense, _rent);
        AddTransaction(10m, Utc(2026, 5, 21, 4, 0), TransactionType.Expense, _food);
        AddTransaction(200m, Utc(2026, 5, 25, 4, 0), TransactionType.Income, _salary);
        AddTransaction(999m, Utc(2026, 5, 10, 4, 0), TransactionType.Expense, userId: Guid.NewGuid()); // someone else's
        AddTransaction(999m, Utc(2026, 6, 1, 0, 0), TransactionType.Expense);                          // after the period
        await _db.SaveChangesAsync();

        var dashboard = await _service.GetDashboardAnalyticsAsync(_userId, new DateTime(2026, 5, 1), new DateTime(2026, 5, 31));

        dashboard.Currency.Should().Be("USD");
        dashboard.TotalExpenses.Should().Be(50m);
        dashboard.TotalIncome.Should().Be(200m);
        dashboard.NetIncome.Should().Be(150m);
        dashboard.TransactionCount.Should().Be(4);
        dashboard.CategoryBreakdown.Select(c => (c.CategoryName, c.TotalAmount, c.Percentage))
            .Should().Equal(("Food", 40m, 80m), ("Rent", 10m, 20m));
        dashboard.MonthlyTrends.Should().ContainSingle()
            .Which.Should().BeEquivalentTo(new { Year = 2026, TotalExpenses = 50m, TotalIncome = 200m, TransactionCount = 4 });
        dashboard.RecentTransactions.Select(t => t.Amount).Should().Equal(200m, 10m, 10m, 30m);
        dashboard.RecentTransactions[0].AccountName.Should().Be("Wallet");
    }

    [Test]
    public async Task Dashboard_ConvertsAtEachTransactionsDayRate_LookingEachDayUpOnce()
    {
        AddTransaction(10m, Utc(2026, 5, 3, 4, 0), TransactionType.Expense, currency: CurrencyCode.EUR);
        AddTransaction(20m, Utc(2026, 5, 3, 9, 0), TransactionType.Expense, currency: CurrencyCode.EUR);
        await _db.SaveChangesAsync();
        _currencyRates.Setup(c => c.GetRateOnAsync("EUR", "USD", new DateOnly(2026, 5, 3)))
            .ReturnsAsync(new VoxSpend.Core.Models.RateQuote(1.5m, DateTimeOffset.UtcNow));

        var dashboard = await _service.GetDashboardAnalyticsAsync(_userId, new DateTime(2026, 5, 1), new DateTime(2026, 5, 31));

        dashboard.TotalExpenses.Should().Be(45m);
        var recent = dashboard.RecentTransactions[0];
        recent.Amount.Should().Be(30m);
        recent.Currency.Should().Be(CurrencyCode.USD);
        recent.OriginalAmount.Should().Be(20m);
        recent.OriginalCurrency.Should().Be(CurrencyCode.EUR);
        _currencyRates.Verify(c => c.GetRateOnAsync("EUR", "USD", new DateOnly(2026, 5, 3)), Times.Once);
    }

    [Test]
    public async Task Dashboard_WithoutADayRate_UsesTheCurrentConversion()
    {
        AddTransaction(1000m, Utc(2026, 5, 3, 4, 0), TransactionType.Income, _salary, currency: CurrencyCode.CNY);
        await _db.SaveChangesAsync();
        _currencyRates.Setup(c => c.ConvertCurrencyAsync(1000m, "CNY", "USD")).ReturnsAsync(140m);

        var dashboard = await _service.GetDashboardAnalyticsAsync(_userId, new DateTime(2026, 5, 1), new DateTime(2026, 5, 31));

        dashboard.TotalIncome.Should().Be(140m);
    }

    [Test]
    public async Task Dashboard_ComparesExpensesWithThePreviousPeriod()
    {
        AddTransaction(40m, Utc(2026, 4, 20, 4, 0), TransactionType.Expense); // previous period
        AddTransaction(500m, Utc(2026, 4, 21, 4, 0), TransactionType.Income); // income is not compared
        AddTransaction(50m, Utc(2026, 5, 10, 4, 0), TransactionType.Expense);
        await _db.SaveChangesAsync();

        var dashboard = await _service.GetDashboardAnalyticsAsync(_userId, new DateTime(2026, 5, 1), new DateTime(2026, 5, 31));

        dashboard.PercentageChange.Should().Be(25m);
    }

    [Test]
    public async Task Monthly_RunningMonth_IsComparedWithTheSameDaysOfLastMonth()
    {
        AddTransaction(40m, Utc(2026, 4, 10, 23, 0), TransactionType.Expense);
        AddTransaction(60m, Utc(2026, 4, 11, 0, 0), TransactionType.Expense); // later in April: not yet comparable
        AddTransaction(300m, Utc(2026, 4, 2, 4, 0), TransactionType.Income, _salary);
        AddTransaction(50m, Utc(2026, 5, 10, 4, 0), TransactionType.Expense);
        await _db.SaveChangesAsync();

        var month = await _service.GetMonthlyAnalyticsAsync(_userId, 2026, 5, today: new DateOnly(2026, 5, 10));

        month.ComparedToSameDays.Should().BeTrue();
        month.TotalExpenses.Should().Be(50m);
        month.PreviousExpenses.Should().Be(40m);
        month.PreviousIncome.Should().Be(300m);
        month.PercentageChange.Should().Be(25m);
    }

    [TestCase(2026, 6, 3)]  // a finished month
    [TestCase(2026, 5, 31)] // the month's last day: it is complete too
    public async Task Monthly_FinishedMonth_IsComparedWithAllOfTheMonthBefore(int year, int month, int day)
    {
        AddTransaction(100m, Utc(2026, 4, 30, 23, 0), TransactionType.Expense);
        AddTransaction(50m, Utc(2026, 5, 10, 4, 0), TransactionType.Expense);
        await _db.SaveChangesAsync();

        var may = await _service.GetMonthlyAnalyticsAsync(_userId, 2026, 5, today: new DateOnly(year, month, day));

        may.ComparedToSameDays.Should().BeFalse();
        may.PreviousExpenses.Should().Be(100m);
        may.PercentageChange.Should().Be(-50m);
    }

    [Test]
    public async Task Monthly_InvalidMonth_IsRejected()
    {
        var act = () => _service.GetMonthlyAnalyticsAsync(_userId, 2026, 13);
        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Test]
    public async Task DayRates_LongPeriod_IsRejected()
    {
        var act = () => _service.GetDayRatesAsync(_userId, new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31));
        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Test]
    public async Task DayRates_OneRatePerDayAndForeignCurrency_LeavingOutUnknownOnes()
    {
        AddTransaction(10m, Utc(2026, 5, 3, 4, 0), TransactionType.Expense, currency: CurrencyCode.MYR);
        AddTransaction(20m, Utc(2026, 5, 3, 9, 0), TransactionType.Expense, currency: CurrencyCode.MYR);
        AddTransaction(20m, Utc(2026, 5, 4, 9, 0), TransactionType.Expense, currency: CurrencyCode.MYR);
        AddTransaction(20m, Utc(2026, 5, 4, 9, 0), TransactionType.Expense, currency: CurrencyCode.JPY);
        AddTransaction(20m, Utc(2026, 5, 5, 9, 0), TransactionType.Expense); // the report currency itself
        AddTransaction(20m, Utc(2026, 6, 1, 0, 0), TransactionType.Expense, currency: CurrencyCode.MYR); // outside
        await _db.SaveChangesAsync();
        _currencyRates.Setup(c => c.GetExchangeRateAsync("MYR", "USD")).ReturnsAsync(0.25m);
        _currencyRates.Setup(c => c.GetExchangeRateAsync("JPY", "USD")).ReturnsAsync((decimal?)null);

        var rates = await _service.GetDayRatesAsync(_userId, new DateOnly(2026, 5, 1), new DateOnly(2026, 5, 31));

        rates.Should().Equal(
            new DayRateDto(new DateOnly(2026, 5, 3), "MYR", 0.25m),
            new DayRateDto(new DateOnly(2026, 5, 4), "MYR", 0.25m));
    }

    [Test]
    public async Task Dashboard_NothingBefore_HasNoPercentageChange()
    {
        AddTransaction(50m, Utc(2026, 5, 10, 4, 0), TransactionType.Expense);
        await _db.SaveChangesAsync();

        var dashboard = await _service.GetDashboardAnalyticsAsync(_userId, new DateTime(2026, 5, 1), new DateTime(2026, 5, 31));

        dashboard.PercentageChange.Should().Be(0m);
        dashboard.CategoryBreakdown.Should().ContainSingle().Which.Percentage.Should().Be(100m);
    }

    [Test]
    public async Task Dashboard_GroupsMonthsInOrder()
    {
        AddTransaction(5m, Utc(2026, 3, 2, 4, 0), TransactionType.Expense);
        AddTransaction(7m, Utc(2026, 1, 2, 4, 0), TransactionType.Expense);
        AddTransaction(9m, Utc(2026, 2, 2, 4, 0), TransactionType.Expense);
        await _db.SaveChangesAsync();

        var dashboard = await _service.GetDashboardAnalyticsAsync(_userId, new DateTime(2026, 1, 1), new DateTime(2026, 3, 31));

        dashboard.MonthlyTrends.Select(m => m.TotalExpenses).Should().Equal(7m, 9m, 5m);
    }

    [Test]
    public async Task Dashboard_UnknownUser_Throws()
    {
        var act = () => _service.GetDashboardAnalyticsAsync(Guid.NewGuid(), new DateTime(2026, 5, 1), new DateTime(2026, 5, 31));

        await act.Should().ThrowAsync<ArgumentException>();
    }

    private static DateTimeOffset Utc(int year, int month, int day, int hour, int minute)
        => new(year, month, day, hour, minute, 0, TimeSpan.Zero);

    private Category AddCategory(int id, string name, string color, TransactionType type)
    {
        var category = new Category
        {
            Id = id, Name = name, Color = color, Type = type, Description = name, Icon = "tag", IsSystem = true
        };
        _db.Categories.Add(category);
        return category;
    }

    private Account AddAccount(int id, Guid userId, string name)
    {
        var account = new Account { Id = id, UserId = userId, Name = name };
        _db.Accounts.Add(account);
        return account;
    }

    private void AddTransaction(
        decimal amount,
        DateTimeOffset date,
        TransactionType type,
        Category? category = null,
        CurrencyCode currency = CurrencyCode.USD,
        Guid? userId = null,
        int? accountId = null)
    {
        _db.Transactions.Add(new Transaction
        {
            Id = _nextId++,
            UserId = userId ?? _userId,
            Description = "test",
            Amount = amount,
            Currency = currency,
            Type = type,
            TransactionDate = date,
            CategoryId = (category ?? (type == TransactionType.Income ? _salary : _food)).Id,
            AccountId = accountId ?? _wallet.Id
        });
    }
}
