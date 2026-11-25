using FluentAssertions;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using VoxSpend.Core.DTOs;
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
        _service = new CategoryService(new CategoryRepository(_context), Mapper, cache);
    }

    [TearDown]
    public override void TearDown()
    {
        _context.Dispose();
        base.TearDown();
    }

    private static Category NewCategory(string name, Guid? userId, bool isSystem = false) => new()
    {
        Name = name,
        Description = name,
        Icon = "x",
        Color = "#000000",
        Type = TransactionType.Expense,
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
}
