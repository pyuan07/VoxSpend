using FluentAssertions;
using Moq;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Services;
using VoxSpend.Data;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;
using VoxSpend.Data.Filters;
using VoxSpend.Data.Interfaces.Repositories;
using VoxSpend.Tests.Helpers;

namespace VoxSpend.Tests.Unit.Services;

/// <summary>GetTotalsAsync: the "this filter: −RM 1,234 · 28 transactions" line on the transaction list.</summary>
[TestFixture]
public class TransactionTotalsTests : TestBase
{
    private AppDbContext _db = null!;
    private TransactionService _service = null!;
    private Guid _userId;
    private long _nextId = 1;

    [SetUp]
    public override void Setup()
    {
        base.Setup();
        _db = CreateInMemoryDbContext();
        _userId = Guid.NewGuid();
        _db.Categories.AddRange(
            new Category { Id = 1, Name = "Food", Color = "#f00", Type = TransactionType.Expense, Description = "Food", Icon = "tag", IsSystem = true },
            new Category { Id = 2, Name = "Salary", Color = "#00f", Type = TransactionType.Income, Description = "Salary", Icon = "tag", IsSystem = true },
            new Category { Id = 3, Name = "Transport", Color = "#0f0", Type = TransactionType.Expense, Description = "Transport", Icon = "tag", IsSystem = true });
        _db.Accounts.Add(new Account { Id = 1, UserId = _userId, Name = "Wallet" });
        _db.SaveChanges();

        var repository = new Mock<ITransactionRepository>();
        repository.Setup(r => r.GetQueryable()).Returns(() => _db.Transactions);
        _service = new TransactionService(
            repository.Object,
            new Mock<ICategoryService>().Object,
            new Mock<ITagService>().Object,
            new Mock<IAccountBalanceService>().Object);
    }

    [TearDown]
    public override void TearDown()
    {
        _db.Dispose();
        base.TearDown();
    }

    [Test]
    public async Task GetTotalsAsync_SumsIncomeAndExpensePerCurrency_AndCountsEverything()
    {
        Add(12m, TransactionType.Expense, "Lunch");
        Add(8m, TransactionType.Expense, "Coffee");
        Add(100m, TransactionType.Income, "Pay", categoryId: 2);
        Add(5m, TransactionType.Expense, "Snack", CurrencyCode.EUR);
        Add(50m, TransactionType.TransferOut, "To bank");
        Add(999m, TransactionType.Expense, "Not mine", userId: Guid.NewGuid());
        await _db.SaveChangesAsync();

        var totals = await _service.GetTotalsAsync(new TransactionFilterSpecification(_userId));

        totals.Count.Should().Be(5);
        totals.ByCurrency.Select(c => c.Currency).Should().Equal("EUR", "USD");
        totals.ByCurrency[0].Should().BeEquivalentTo(new { Income = 0m, Expense = 5m });
        totals.ByCurrency[1].Should().BeEquivalentTo(new { Income = 100m, Expense = 20m });
    }

    [Test]
    public async Task GetTotalsAsync_AppliesTheListFilters()
    {
        Add(12m, TransactionType.Expense, "Lunch at cafe");
        Add(8m, TransactionType.Expense, "Coffee");
        Add(100m, TransactionType.Income, "Pay", categoryId: 2);
        await _db.SaveChangesAsync();

        var totals = await _service.GetTotalsAsync(
            new TransactionFilterSpecification(_userId).WithCategories(new[] { 1 }).WithSearchTerm("lunch"));

        totals.Count.Should().Be(1);
        totals.ByCurrency.Should().ContainSingle().Which.Should().BeEquivalentTo(new { Currency = "USD", Income = 0m, Expense = 12m });
    }

    [Test]
    public async Task GetTotalsAsync_ListsCategoriesExpensesFirstLargestFirst()
    {
        Add(12m, TransactionType.Expense, "Lunch");
        Add(8m, TransactionType.Expense, "Coffee");
        Add(30m, TransactionType.Expense, "Bus", categoryId: 3);
        Add(100m, TransactionType.Income, "Pay", categoryId: 2);
        Add(50m, TransactionType.TransferOut, "To bank");
        await _db.SaveChangesAsync();

        var totals = await _service.GetTotalsAsync(new TransactionFilterSpecification(_userId));

        totals.TopCategories.Select(c => (c.Name, c.Type, c.Total, c.Count)).Should().Equal(
            ("Transport", "Expense", 30m, 1),
            ("Food", "Expense", 20m, 2),
            ("Salary", "Income", 100m, 1));
        totals.TopCategories[1].Should().BeEquivalentTo(new { CategoryId = 1, Color = "#f00", Currency = "USD" });
    }

    [Test]
    public async Task GetTotalsAsync_FiltersByTypeAccountAndTag()
    {
        Add(12m, TransactionType.Expense, "Lunch");
        Add(100m, TransactionType.Income, "Pay", categoryId: 2);
        Add(30m, TransactionType.Expense, "Bus", categoryId: 3);
        await _db.SaveChangesAsync();
        var bus = _db.Transactions.Single(t => t.Description == "Bus");
        bus.AccountId = 2;
        _db.TransactionTags.Add(new TransactionTag { TransactionId = bus.Id, TagId = 7 });
        await _db.SaveChangesAsync();

        async Task<decimal> SpentAsync(TransactionFilterSpecification filter) =>
            (await _service.GetTotalsAsync(filter)).ByCurrency.Sum(c => c.Expense - c.Income);
        TransactionFilterSpecification Mine() => new(_userId);

        (await SpentAsync(Mine().WithType(TransactionType.Expense))).Should().Be(42m);
        (await SpentAsync(Mine().WithType(TransactionType.Income))).Should().Be(-100m);
        (await SpentAsync(Mine().WithAccount(2))).Should().Be(30m);
        (await SpentAsync(Mine().WithTag(7))).Should().Be(30m);
        (await SpentAsync(Mine().WithTag(8))).Should().Be(0m);
        (await SpentAsync(Mine().WithType(null).WithAccount(null).WithTag(null))).Should().Be(-58m);
    }

    [Test]
    public async Task GetTotalsAsync_IsEmptyWhenNothingMatches()
    {
        var totals = await _service.GetTotalsAsync(new TransactionFilterSpecification(_userId));

        totals.Count.Should().Be(0);
        totals.ByCurrency.Should().BeEmpty();
        totals.TopCategories.Should().BeEmpty();
    }

    private void Add(decimal amount, TransactionType type, string description,
        CurrencyCode currency = CurrencyCode.USD, int categoryId = 1, Guid? userId = null)
    {
        _db.Transactions.Add(new Transaction
        {
            Id = _nextId++,
            UserId = userId ?? _userId,
            Description = description,
            Amount = amount,
            Currency = currency,
            Type = type,
            TransactionDate = new DateTimeOffset(2026, 6, 10, 0, 0, 0, TimeSpan.Zero),
            CategoryId = categoryId,
            AccountId = 1
        });
    }
}
