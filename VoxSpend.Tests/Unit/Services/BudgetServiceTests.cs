using FluentAssertions;
using Moq;
using VoxSpend.Core.Dtos;
using VoxSpend.Core.Exceptions;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Services;
using VoxSpend.Data;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;
using VoxSpend.Data.Interfaces.Repositories;
using VoxSpend.Data.Repositories.Implementations;
using VoxSpend.Tests.Helpers;

namespace VoxSpend.Tests.Unit.Services;

[TestFixture]
public class BudgetServiceTests : TestBase
{
    private const string Shanghai = "Asia/Shanghai"; // UTC+8, no DST

    private AppDbContext _db = null!;
    private Mock<ICurrencyRateService> _currencyRates = null!;
    private BudgetService _service = null!;
    private Guid _userId;
    private Guid _otherUserId;
    private Category _food = null!;
    private Category _rent = null!;
    private Category _salary = null!;
    private Category _othersCategory = null!;
    private long _nextTransactionId = 1;

    [SetUp]
    public override void Setup()
    {
        base.Setup();
        _db = CreateInMemoryDbContext();
        _userId = Guid.NewGuid();
        _otherUserId = Guid.NewGuid();

        _food = AddCategory(1, "Food", TransactionType.Expense);
        _rent = AddCategory(2, "Rent", TransactionType.Expense);
        _salary = AddCategory(3, "Salary", TransactionType.Income);
        _othersCategory = AddCategory(4, "Hobby", TransactionType.Expense, ownerId: _otherUserId);
        _db.SaveChanges();

        var transactions = new Mock<ITransactionRepository>();
        transactions.Setup(r => r.GetQueryable()).Returns(() => _db.Transactions);

        var users = new Mock<IUserService>();
        users.Setup(u => u.GetUserByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Guid id) => new User
        {
            Id = id,
            Email = "budget@example.test",
            Username = "budget-user",
            PasswordHash = "x",
            DefaultCurrency = CurrencyCode.USD
        });

        _currencyRates = new Mock<ICurrencyRateService>(MockBehavior.Strict);
        _service = new BudgetService(
            new BudgetRepository(_db),
            new CategoryRepository(_db),
            transactions.Object,
            users.Object,
            _currencyRates.Object,
            Mapper);
    }

    [TearDown]
    public override void TearDown()
    {
        _db.Dispose();
        base.TearDown();
    }

    [TestCase(0, "ok")]
    [TestCase(79.99, "ok")]
    [TestCase(80, "warning")]
    [TestCase(99.99, "warning")]
    [TestCase(100, "exceeded")]
    [TestCase(150, "exceeded")]
    public void GetState_AppliesWarningAt80AndExceededAt100Percent(decimal spent, string expected)
    {
        BudgetService.GetState(spent, 100m).Should().Be(expected);
    }

    [Test]
    public async Task GetStatusAsync_ReportsLimitSpentRemainingPercentAndState()
    {
        var food = await CreateBudget(_food, 200m);
        var rent = await CreateBudget(_rent, 1000m);
        AddTransaction(120m, Utc(2026, 3, 5, 12), _food);
        AddTransaction(50m, Utc(2026, 3, 9, 12), _food);
        AddTransaction(1000m, Utc(2026, 3, 1, 12), _rent);
        await _db.SaveChangesAsync();

        var status = await _service.GetStatusAsync(_userId, 2026, 3, null);

        status.Should().BeEquivalentTo(new { Year = 2026, Month = 3, Currency = "USD", WarningCount = 1, ExceededCount = 1 });
        status.Items.Should().HaveCount(2);
        status.Items.Single(i => i.BudgetId == food.Id).Should().BeEquivalentTo(new
        {
            CategoryId = _food.Id, CategoryName = "Food", Limit = 200m, Spent = 170m, Remaining = 30m,
            Percent = 85m, State = BudgetStates.Warning
        });
        status.Items.Single(i => i.BudgetId == rent.Id).Should().BeEquivalentTo(new
        {
            Spent = 1000m, Remaining = 0m, Percent = 100m, State = BudgetStates.Exceeded
        });
    }

    [Test]
    public async Task GetStatusAsync_BudgetWithoutSpending_IsOkWithFullRemaining()
    {
        await CreateBudget(_food, 300m);

        var status = await _service.GetStatusAsync(_userId, 2026, 3, null);

        status.Items.Should().ContainSingle().Which.Should().BeEquivalentTo(new
        {
            Spent = 0m, Remaining = 300m, Percent = 0m, State = BudgetStates.Ok
        });
        status.WarningCount.Should().Be(0);
        status.ExceededCount.Should().Be(0);
    }

    [Test]
    public async Task GetStatusAsync_OverspentBudget_HasNegativeRemaining()
    {
        await CreateBudget(_food, 100m);
        AddTransaction(130m, Utc(2026, 3, 10, 12), _food);
        await _db.SaveChangesAsync();

        var item = (await _service.GetStatusAsync(_userId, 2026, 3, null)).Items.Single();

        item.Remaining.Should().Be(-30m);
        item.Percent.Should().Be(130m);
        item.State.Should().Be(BudgetStates.Exceeded);
    }

    [Test]
    public async Task GetStatusAsync_UsesLocalMonthBoundariesOfTheUsersTimeZone()
    {
        // Shanghai is UTC+8: March local starts at 28 Feb 16:00 UTC and ends before 31 March 16:00 UTC.
        await CreateBudget(_food, 1000m);
        AddTransaction(1m, Utc(2026, 2, 28, 15, 59), _food);  // 28 Feb 23:59 local - before
        AddTransaction(10m, Utc(2026, 2, 28, 16, 0), _food);  // 1 Mar 00:00 local - first instant
        AddTransaction(100m, Utc(2026, 3, 31, 15, 59), _food); // 31 Mar 23:59 local - last minute
        AddTransaction(1000m, Utc(2026, 3, 31, 16, 0), _food); // 1 Apr 00:00 local - after
        await _db.SaveChangesAsync();

        var local = await _service.GetStatusAsync(_userId, 2026, 3, Shanghai);
        var utc = await _service.GetStatusAsync(_userId, 2026, 3, null);

        local.TimeZone.Should().Be(Shanghai);
        local.Items.Single().Spent.Should().Be(110m);
        utc.TimeZone.Should().Be("UTC");
        utc.Items.Single().Spent.Should().Be(1100m); // in UTC: the 28 Feb rows are February, both 31 Mar rows are March
    }

    [Test]
    public async Task GetStatusAsync_UnknownTimeZone_FallsBackToUtc()
    {
        await CreateBudget(_food, 100m);
        AddTransaction(5m, Utc(2026, 3, 31, 23, 30), _food);
        await _db.SaveChangesAsync();

        var status = await _service.GetStatusAsync(_userId, 2026, 3, "Not/AZone");

        status.TimeZone.Should().Be("UTC");
        status.Items.Single().Spent.Should().Be(5m);
    }

    [Test]
    public async Task GetStatusAsync_ConvertsForeignCurrencyToTheDefaultCurrency()
    {
        await CreateBudget(_food, 100m);
        AddTransaction(20m, Utc(2026, 3, 3, 12), _food, currency: CurrencyCode.EUR);
        AddTransaction(10m, Utc(2026, 3, 4, 12), _food);
        await _db.SaveChangesAsync();
        _currencyRates.Setup(c => c.ConvertCurrencyAsync(20m, "EUR", "USD")).ReturnsAsync(22m);

        var item = (await _service.GetStatusAsync(_userId, 2026, 3, null)).Items.Single();

        item.Spent.Should().Be(32m);
        _currencyRates.Verify(c => c.ConvertCurrencyAsync(It.IsAny<decimal>(), It.IsAny<string>(), It.IsAny<string>()), Times.Once);
    }

    [Test]
    public async Task GetStatusAsync_CountsOnlyTheUsersExpensesInBudgetedCategories()
    {
        await CreateBudget(_food, 100m);
        AddTransaction(10m, Utc(2026, 3, 3, 12), _food);
        AddTransaction(500m, Utc(2026, 3, 3, 12), _food, userId: _otherUserId);    // someone else's
        AddTransaction(40m, Utc(2026, 3, 3, 12), _food, TransactionType.TransferOut); // transfer
        AddTransaction(40m, Utc(2026, 3, 3, 12), _food, TransactionType.Income);     // not an expense
        AddTransaction(70m, Utc(2026, 3, 3, 12), _rent);                             // no budget
        await _db.SaveChangesAsync();

        var status = await _service.GetStatusAsync(_userId, 2026, 3, null);

        status.Items.Should().ContainSingle().Which.Spent.Should().Be(10m);
    }

    [Test]
    public async Task GetStatusAsync_DoesNotIncludeOtherUsersBudgets()
    {
        await CreateBudget(_food, 100m, _otherUserId);

        var status = await _service.GetStatusAsync(_userId, 2026, 3, null);

        status.Items.Should().BeEmpty();
    }

    [TestCase(2026, 0)]
    [TestCase(2026, 13)]
    [TestCase(1999, 5)]
    public async Task GetStatusAsync_RejectsInvalidMonth(int year, int month)
    {
        var act = () => _service.GetStatusAsync(_userId, year, month, null);

        await act.Should().ThrowAsync<ArgumentOutOfRangeException>();
    }

    [Test]
    public async Task CreateBudgetAsync_RejectsSecondBudgetForTheSameCategory()
    {
        await CreateBudget(_food, 100m);

        var act = () => CreateBudget(_food, 200m);

        await act.Should().ThrowAsync<ValidationException>();
    }

    [Test]
    public async Task CreateBudgetAsync_AllowsTheSameCategoryForDifferentUsers()
    {
        await CreateBudget(_food, 100m, _otherUserId);

        var budget = await CreateBudget(_food, 200m);

        budget.Should().BeEquivalentTo(new { CategoryId = _food.Id, CategoryName = "Food", Amount = 200m });
    }

    [Test]
    public async Task CreateBudgetAsync_RejectsAnotherUsersCategory()
    {
        var act = () => CreateBudget(_othersCategory, 100m);

        await act.Should().ThrowAsync<ValidationException>();
    }

    [Test]
    public async Task CreateBudgetAsync_RejectsIncomeCategory()
    {
        var act = () => CreateBudget(_salary, 100m);

        await act.Should().ThrowAsync<ValidationException>();
    }

    [Test]
    public async Task UpdateAndDelete_OtherUsersBudget_AreNotFound()
    {
        var others = await CreateBudget(_food, 100m, _otherUserId);

        var update = () => _service.UpdateBudgetAsync(others.Id, Save(_food, 1m), _userId);
        var delete = () => _service.DeleteBudgetAsync(others.Id, _userId);

        await update.Should().ThrowAsync<EntityNotFoundException>();
        await delete.Should().ThrowAsync<EntityNotFoundException>();
        (await _service.GetBudgetByIdAsync(others.Id, _userId)).Should().BeNull();
        (await _service.GetBudgetByIdAsync(others.Id, _otherUserId))!.Amount.Should().Be(100m);
    }

    [Test]
    public async Task UpdateBudgetAsync_ChangesAmountAndCategory()
    {
        var budget = await CreateBudget(_food, 100m);

        var updated = await _service.UpdateBudgetAsync(budget.Id, Save(_rent, 250m, " rent cap "), _userId);

        updated.Should().BeEquivalentTo(new { CategoryId = _rent.Id, CategoryName = "Rent", Amount = 250m, Notes = "rent cap" });
        (await _service.GetBudgetsAsync(_userId)).Should().ContainSingle().Which.CategoryId.Should().Be(_rent.Id);
    }

    [Test]
    public async Task DeleteBudgetAsync_RemovesTheBudget()
    {
        var budget = await CreateBudget(_food, 100m);

        await _service.DeleteBudgetAsync(budget.Id, _userId);

        (await _service.GetBudgetsAsync(_userId)).Should().BeEmpty();
    }

    private Task<BudgetDto> CreateBudget(Category category, decimal amount, Guid? userId = null)
        => _service.CreateBudgetAsync(Save(category, amount), userId ?? _userId);

    private static SaveBudgetDto Save(Category category, decimal amount, string? notes = null)
        => new() { CategoryId = category.Id, Amount = amount, Notes = notes };

    private static DateTimeOffset Utc(int year, int month, int day, int hour, int minute = 0)
        => new(year, month, day, hour, minute, 0, TimeSpan.Zero);

    private Category AddCategory(int id, string name, TransactionType type, Guid? ownerId = null)
    {
        var category = new Category
        {
            Id = id, Name = name, Description = name, Icon = "tag", Color = "#888888", Type = type,
            IsSystem = ownerId == null, UserId = ownerId
        };
        _db.Categories.Add(category);
        return category;
    }

    private void AddTransaction(
        decimal amount,
        DateTimeOffset date,
        Category category,
        TransactionType type = TransactionType.Expense,
        CurrencyCode currency = CurrencyCode.USD,
        Guid? userId = null)
    {
        _db.Transactions.Add(new Transaction
        {
            Id = _nextTransactionId++,
            UserId = userId ?? _userId,
            Description = "test",
            Amount = amount,
            Currency = currency,
            Type = type,
            TransactionDate = date,
            CategoryId = category.Id,
            AccountId = 1
        });
    }
}
