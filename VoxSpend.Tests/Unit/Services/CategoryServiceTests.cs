using FluentAssertions;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using VoxSpend.Core.DTOs;
using VoxSpend.Core.Exceptions;
using VoxSpend.Core.Services;
using VoxSpend.Data;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;
using VoxSpend.Data.Repositories.Implementations;
using VoxSpend.Tests.Helpers;

namespace VoxSpend.Tests.Unit.Services;

/// <summary>
/// Scenario: a user manages their categories alongside the shared system categories,
/// and can never see or change another user's categories.
/// </summary>
[TestFixture]
public class CategoryServiceTests : TestBase
{
    private AppDbContext _context = null!;
    private CategoryService _service = null!;
    private readonly Guid _alice = Guid.NewGuid();
    private readonly Guid _bob = Guid.NewGuid();
    private Category _system = null!;
    private Category _aliceOwn = null!;
    private Category _bobOwn = null!;

    [SetUp]
    public override void Setup()
    {
        base.Setup();
        _context = CreateInMemoryDbContext();

        _system = NewCategory("Food", userId: null, isSystem: true);
        _aliceOwn = NewCategory("Alice Hobbies", _alice);
        _bobOwn = NewCategory("Bob Secret", _bob);
        _context.Categories.AddRange(_system, _aliceOwn, _bobOwn);
        _context.SaveChanges();

        var cache = new MemoryCacheService(new MemoryCache(new MemoryCacheOptions()), NullLogger<MemoryCacheService>.Instance);
        _service = new CategoryService(new CategoryRepository(_context), cache);
    }

    [TearDown]
    public override void TearDown()
    {
        _context.Dispose();
        base.TearDown();
    }

    private static Category NewCategory(string name, Guid? userId, bool isSystem = false,
        TransactionType type = TransactionType.Expense) => new()
    {
        Name = name,
        Description = name,
        Icon = "x",
        Color = "#000000",
        Type = type,
        UserId = userId,
        IsSystem = isSystem
    };

    [Test]
    public async Task GetCategories_ReturnsSystemAndOwnOnly()
    {
        var names = (await _service.GetCategoriesAsync(_alice)).Select(c => c.Name);

        names.Should().BeEquivalentTo("Food", "Alice Hobbies");
    }

    [Test]
    public async Task GetCategories_CacheIsPerUser()
    {
        await _service.GetCategoriesAsync(_alice); // warm Alice's cache

        var bobNames = (await _service.GetCategoriesAsync(_bob)).Select(c => c.Name);

        bobNames.Should().BeEquivalentTo("Food", "Bob Secret");
    }

    [Test]
    public async Task GetCategoryById_OtherUsersCategory_ReturnsNull()
    {
        (await _service.GetCategoryByIdAsync(_bobOwn.Id, _alice)).Should().BeNull();
        (await _service.GetCategoryByIdAsync(_system.Id, _alice)).Should().NotBeNull();
    }

    [Test]
    public async Task Create_ForcesOwnerAndIgnoresClientIsSystemFlag()
    {
        var created = await _service.CreateCategoryAsync(
            new CategoryDto { Name = "Pets", Description = "d", Icon = "i", Color = "#111111", IsSystem = true }, _alice);

        var row = _context.Categories.Single(c => c.Id == created.Id);
        row.UserId.Should().Be(_alice);
        row.IsSystem.Should().BeFalse();
        (await _service.GetCategoriesAsync(_alice)).Should().Contain(c => c.Name == "Pets");
        (await _service.GetCategoriesAsync(_bob)).Should().NotContain(c => c.Name == "Pets");
    }

    [Test]
    public async Task Update_OtherUsersCategory_ReturnsNullAndLeavesItUnchanged()
    {
        var result = await _service.UpdateCategoryAsync(_bobOwn.Id, new CategoryDto { Name = "Hacked" }, _alice);

        result.Should().BeNull();
        _context.Categories.Single(c => c.Id == _bobOwn.Id).Name.Should().Be("Bob Secret");
    }

    [Test]
    public async Task Update_OwnCategory_Succeeds()
    {
        var result = await _service.UpdateCategoryAsync(_aliceOwn.Id,
            new CategoryDto { Name = "Renamed", Description = "d", Icon = "i", Color = "#222222" }, _alice);

        result!.Name.Should().Be("Renamed");
    }

    [Test]
    public async Task Delete_OtherUsersOrSystemCategory_ReturnsFalse()
    {
        (await _service.DeleteCategoryAsync(_bobOwn.Id, _alice)).Should().BeFalse();
        (await _service.DeleteCategoryAsync(_system.Id, _alice)).Should().BeFalse();
        _context.Categories.Should().HaveCount(3);
    }

    [Test]
    public async Task Delete_OwnCategory_RemovesItFromList()
    {
        await _service.GetCategoriesAsync(_alice); // cached before delete

        (await _service.DeleteCategoryAsync(_aliceOwn.Id, _alice)).Should().BeTrue();

        (await _service.GetCategoriesAsync(_alice)).Should().NotContain(c => c.Id == _aliceOwn.Id);
    }

    [Test]
    public async Task GetOrCreateSystemCategory_IsSharedAndIdempotent()
    {
        var template = new CategoryDto { Name = "Transfer", Description = "d", Icon = "i", Color = "#333333" };

        var first = await _service.GetOrCreateSystemCategoryAsync(template);
        var second = await _service.GetOrCreateSystemCategoryAsync(template);

        second.Id.Should().Be(first.Id);
        _context.Categories.Single(c => c.Id == first.Id).UserId.Should().BeNull();
        (await _service.GetCategoriesAsync(_bob)).Should().Contain(c => c.Id == first.Id);
    }

    private Category AddCategory(string name, Guid? userId, TransactionType type = TransactionType.Expense)
    {
        var category = NewCategory(name, userId, type: type);
        _context.Categories.Add(category);
        _context.SaveChanges();
        return category;
    }

    private void AddTransaction(int categoryId, Guid userId)
    {
        _context.Transactions.Add(new Transaction
        {
            UserId = userId,
            Description = "t",
            Amount = 10m,
            Currency = CurrencyCode.USD,
            Type = TransactionType.Expense,
            TransactionDate = DateTimeOffset.UtcNow,
            CategoryId = categoryId,
            AccountId = 1
        });
        _context.SaveChanges();
    }

    private void AddRecurring(int categoryId, Guid userId)
    {
        _context.RecurringTransactions.Add(new RecurringTransaction
        {
            UserId = userId,
            Name = "r",
            Description = "r",
            Amount = 5m,
            CategoryId = categoryId,
            AccountId = 1,
            StartDate = DateTimeOffset.UtcNow
        });
        _context.SaveChanges();
    }

    private void AddBudget(int categoryId, Guid userId)
    {
        _context.Budgets.Add(new Budget { UserId = userId, CategoryId = categoryId, Amount = 100m, StartDate = DateTime.UtcNow });
        _context.SaveChanges();
    }

    [Test]
    public async Task GetCategoriesWithUsage_CountsOnlyTheCallersRows()
    {
        AddTransaction(_system.Id, _alice);
        AddTransaction(_system.Id, _alice);
        AddTransaction(_system.Id, _bob);
        AddRecurring(_aliceOwn.Id, _alice);

        var list = (await _service.GetCategoriesWithUsageAsync(_alice)).ToDictionary(c => c.Id);

        list[_system.Id].TransactionCount.Should().Be(2);
        list[_system.Id].TypeLocked.Should().BeTrue();
        list[_aliceOwn.Id].TransactionCount.Should().Be(0);
        list[_aliceOwn.Id].RecurringTransactionCount.Should().Be(1);
        list[_aliceOwn.Id].TypeLocked.Should().BeTrue();
    }

    [Test]
    public async Task GetCategoriesWithUsage_CountsBudgetsAndLocksTypeWhenOnlyBudgetExists()
    {
        AddBudget(_aliceOwn.Id, _alice);
        AddBudget(_aliceOwn.Id, _bob);

        var list = (await _service.GetCategoriesWithUsageAsync(_alice)).ToDictionary(c => c.Id);

        list[_aliceOwn.Id].TransactionCount.Should().Be(0);
        list[_aliceOwn.Id].RecurringTransactionCount.Should().Be(0);
        list[_aliceOwn.Id].BudgetCount.Should().Be(1);
        list[_aliceOwn.Id].TypeLocked.Should().BeTrue();
    }

    [Test]
    public async Task GetCategoriesWithUsage_IsFreshAndLeavesTheCachedListCountFree()
    {
        await _service.GetCategoriesWithUsageAsync(_alice); // cached with no usage
        AddTransaction(_aliceOwn.Id, _alice);

        (await _service.GetCategoriesWithUsageAsync(_alice)).Single(c => c.Id == _aliceOwn.Id)
            .TransactionCount.Should().Be(1);
        (await _service.GetCategoriesAsync(_alice)).Single(c => c.Id == _aliceOwn.Id)
            .TransactionCount.Should().Be(0);
    }

    [Test]
    public async Task Update_TypeChangeOnUsedCategory_IsRefused()
    {
        AddTransaction(_aliceOwn.Id, _alice);

        var act = () => _service.UpdateCategoryAsync(_aliceOwn.Id,
            new CategoryDto { Name = "Alice Hobbies", Type = TransactionType.Income }, _alice);

        await act.Should().ThrowAsync<ValidationException>();
        _context.Categories.Single(c => c.Id == _aliceOwn.Id).Type.Should().Be(TransactionType.Expense);
    }

    [Test]
    public async Task Update_TypeChangeOnUnusedCategory_Succeeds()
    {
        var result = await _service.UpdateCategoryAsync(_aliceOwn.Id,
            new CategoryDto { Name = "Alice Hobbies", Type = TransactionType.Income }, _alice);

        result!.Type.Should().Be(TransactionType.Income);
    }

    [Test]
    public async Task Update_TypeChangeOnCategoryWithOnlyBudget_IsRefused()
    {
        AddBudget(_aliceOwn.Id, _alice);

        var act = () => _service.UpdateCategoryAsync(_aliceOwn.Id,
            new CategoryDto { Name = "Alice Hobbies", Type = TransactionType.Income }, _alice);

        await act.Should().ThrowAsync<ValidationException>();
        _context.Categories.Single(c => c.Id == _aliceOwn.Id).Type.Should().Be(TransactionType.Expense);
    }

    [Test]
    public async Task Delete_UsedCategoryWithoutTarget_IsRefused()
    {
        AddTransaction(_aliceOwn.Id, _alice);

        var act = () => _service.DeleteCategoryAsync(_aliceOwn.Id, _alice);

        await act.Should().ThrowAsync<ValidationException>();
        _context.Categories.Should().Contain(c => c.Id == _aliceOwn.Id);
    }

    [Test]
    public async Task Delete_CategoryWithOnlyBudgetWithoutTarget_IsRefused()
    {
        AddBudget(_aliceOwn.Id, _alice);

        var act = () => _service.DeleteCategoryAsync(_aliceOwn.Id, _alice);

        await act.Should().ThrowAsync<ValidationException>();
        _context.Categories.Should().Contain(c => c.Id == _aliceOwn.Id);
        _context.Budgets.Should().OnlyContain(b => b.CategoryId == _aliceOwn.Id);
    }

    [Test]
    public async Task Delete_CategoryWithOnlyBudgetWithTarget_MovesBudgetThenDeletes()
    {
        AddBudget(_aliceOwn.Id, _alice);

        (await _service.DeleteCategoryAsync(_aliceOwn.Id, _alice, moveToCategoryId: _system.Id)).Should().BeTrue();

        _context.Categories.Should().NotContain(c => c.Id == _aliceOwn.Id);
        _context.Budgets.Should().OnlyContain(b => b.CategoryId == _system.Id);
        var systemWithUsage = (await _service.GetCategoriesWithUsageAsync(_alice)).Single(c => c.Id == _system.Id);
        systemWithUsage.BudgetCount.Should().Be(1);
        systemWithUsage.TypeLocked.Should().BeTrue();
    }

    [Test]
    public async Task Delete_WithTarget_MovesTransactionsRecurringAndBudgetsThenDeletes()
    {
        AddTransaction(_aliceOwn.Id, _alice);
        AddRecurring(_aliceOwn.Id, _alice);
        AddBudget(_aliceOwn.Id, _alice);

        (await _service.DeleteCategoryAsync(_aliceOwn.Id, _alice, moveToCategoryId: _system.Id)).Should().BeTrue();

        _context.Categories.Should().NotContain(c => c.Id == _aliceOwn.Id);
        _context.Transactions.Should().OnlyContain(t => t.CategoryId == _system.Id);
        _context.RecurringTransactions.Should().OnlyContain(r => r.CategoryId == _system.Id);
        _context.Budgets.Should().OnlyContain(b => b.CategoryId == _system.Id);
        (await _service.GetCategoriesWithUsageAsync(_alice)).Single(c => c.Id == _system.Id)
            .TransactionCount.Should().Be(1);
    }

    [Test]
    public async Task Delete_WithTargetOfOtherType_IsRefusedAndMovesNothing()
    {
        var salary = AddCategory("Side income", _alice, TransactionType.Income);
        AddTransaction(_aliceOwn.Id, _alice);

        var act = () => _service.DeleteCategoryAsync(_aliceOwn.Id, _alice, moveToCategoryId: salary.Id);

        await act.Should().ThrowAsync<ValidationException>();
        _context.Transactions.Should().OnlyContain(t => t.CategoryId == _aliceOwn.Id);
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Delete_WithTargetThatIsSelfOrAnotherUsers_IsRefused(bool self)
    {
        AddTransaction(_aliceOwn.Id, _alice);
        var target = self ? _aliceOwn.Id : _bobOwn.Id;

        var act = () => _service.DeleteCategoryAsync(_aliceOwn.Id, _alice, moveToCategoryId: target);

        await act.Should().ThrowAsync<ValidationException>();
        _context.Categories.Should().Contain(c => c.Id == _aliceOwn.Id);
        _context.Transactions.Should().OnlyContain(t => t.CategoryId == _aliceOwn.Id);
    }
}
