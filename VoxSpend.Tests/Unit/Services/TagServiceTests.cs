using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using VoxSpend.Core.DTOs;
using VoxSpend.Core.Services;
using VoxSpend.Data;
using VoxSpend.Data.Entities;

namespace VoxSpend.Tests.Unit.Services;

/// <summary>
/// Scenario: a user organises transactions with tags. They see and change only their own tags,
/// names are unique per user (ignoring case), and deleting a tag removes it from transactions.
/// </summary>
[TestFixture]
public class TagServiceTests
{
    private static readonly Guid Me = Guid.NewGuid();
    private static readonly Guid SomeoneElse = Guid.NewGuid();

    private AppDbContext _db = null!;
    private TagService _service = null!;

    [SetUp]
    public void SetUp()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"tags-{Guid.NewGuid()}")
            .Options;
        _db = new AppDbContext(options);
        _service = new TagService(_db, NullLogger<TagService>.Instance);
    }

    [TearDown]
    public void TearDown() => _db.Dispose();

    private async Task<Tag> AddTagAsync(string name, Guid userId)
    {
        var tag = new Tag { Name = name, UserId = userId };
        _db.Tags.Add(tag);
        await _db.SaveChangesAsync();
        return tag;
    }

    [Test]
    public async Task GetTags_ReturnsOnlyMine_SortedByName()
    {
        await AddTagAsync("travel", Me);
        await AddTagAsync("work", SomeoneElse);
        await AddTagAsync("coffee", Me);

        var tags = await _service.GetTagsAsync(Me);

        tags.Select(t => t.Name).Should().Equal("coffee", "travel");
    }

    [Test]
    public async Task GetTags_CountsTheTransactionsOfEachTag()
    {
        var coffee = await AddTagAsync("coffee", Me);
        await AddTagAsync("travel", Me);
        _db.TransactionTags.AddRange(
            new TransactionTag { TransactionId = 1, TagId = coffee.Id },
            new TransactionTag { TransactionId = 2, TagId = coffee.Id });
        await _db.SaveChangesAsync();

        var tags = await _service.GetTagsAsync(Me);

        tags.Select(t => (t.Name, t.TransactionCount)).Should().Equal(("coffee", 2), ("travel", 0));
    }

    [Test]
    public async Task GetTagById_SomeoneElsesTag_IsNotFound()
    {
        var theirs = await AddTagAsync("work", SomeoneElse);

        (await _service.GetTagByIdAsync(theirs.Id, Me)).Should().BeNull();
        (await _service.GetTagByIdAsync(theirs.Id, SomeoneElse))!.Name.Should().Be("work");
    }

    [Test]
    public async Task Suggestions_AreMine_MatchTheSearch_AndMostUsedFirst()
    {
        var trip = await AddTagAsync("trip", Me);
        var travel = await AddTagAsync("travel", Me);
        await AddTagAsync("tram", SomeoneElse);
        await AddTagAsync("food", Me);
        _db.TransactionTags.AddRange(
            new TransactionTag { TransactionId = 1, TagId = travel.Id },
            new TransactionTag { TransactionId = 2, TagId = travel.Id },
            new TransactionTag { TransactionId = 3, TagId = trip.Id });
        await _db.SaveChangesAsync();

        var suggestions = (await _service.GetTagSuggestionsAsync(Me, "tr", limit: 5)).ToList();

        suggestions.Select(s => s.Name).Should().Equal("travel", "trip");
        suggestions[0].UsageCount.Should().Be(2);
    }

    [Test]
    public async Task Create_SetsTheOwner()
    {
        var tag = await _service.CreateTagAsync(new CreateTagDto { Name = "gifts", Color = "#FF0000" }, Me);

        tag.UserId.Should().Be(Me);
        (await _db.Tags.SingleAsync()).Color.Should().Be("#FF0000");
    }

    [Test]
    public async Task Create_DuplicateNameIgnoringCase_IsRefused()
    {
        await AddTagAsync("Travel", Me);

        var act = () => _service.CreateTagAsync(new CreateTagDto { Name = "travel" }, Me);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*already exists*");
    }

    [Test]
    public async Task Create_SameNameAsAnotherUsersTag_IsAllowed()
    {
        await AddTagAsync("travel", SomeoneElse);

        await _service.CreateTagAsync(new CreateTagDto { Name = "travel" }, Me);

        (await _db.Tags.CountAsync()).Should().Be(2);
    }

    [Test]
    public async Task Update_ChangesMyTag()
    {
        var tag = await AddTagAsync("travel", Me);

        await _service.UpdateTagAsync(tag.Id, new UpdateTagDto { Name = "trips", Description = "holidays", Color = "#00FF00" }, Me);

        var saved = await _db.Tags.SingleAsync();
        saved.Name.Should().Be("trips");
        saved.Description.Should().Be("holidays");
        saved.Color.Should().Be("#00FF00");
    }

    [Test]
    public async Task Update_KeepingItsOwnName_IsAllowed()
    {
        var tag = await AddTagAsync("travel", Me);

        var act = () => _service.UpdateTagAsync(tag.Id, new UpdateTagDto { Name = "Travel" }, Me);

        await act.Should().NotThrowAsync();
    }

    [Test]
    public async Task Update_ToAnotherOfMyTagsNames_IsRefused()
    {
        await AddTagAsync("food", Me);
        var tag = await AddTagAsync("travel", Me);

        var act = () => _service.UpdateTagAsync(tag.Id, new UpdateTagDto { Name = "FOOD" }, Me);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*already exists*");
    }

    [Test]
    public async Task Update_SomeoneElsesTag_IsRefusedAndUnchanged()
    {
        var theirs = await AddTagAsync("work", SomeoneElse);

        var act = () => _service.UpdateTagAsync(theirs.Id, new UpdateTagDto { Name = "mine now" }, Me);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*not found*");
        (await _db.Tags.SingleAsync()).Name.Should().Be("work");
    }

    [Test]
    public async Task Delete_RemovesTheTagAndItsTransactionLinks()
    {
        var tag = await AddTagAsync("travel", Me);
        var other = await AddTagAsync("food", Me);
        _db.TransactionTags.AddRange(
            new TransactionTag { TransactionId = 1, TagId = tag.Id },
            new TransactionTag { TransactionId = 1, TagId = other.Id });
        await _db.SaveChangesAsync();

        (await _service.DeleteTagAsync(tag.Id, Me)).Should().BeTrue();

        (await _db.Tags.Select(t => t.Name).ToListAsync()).Should().Equal("food");
        (await _db.TransactionTags.Select(tt => tt.TagId).ToListAsync()).Should().Equal(other.Id);
    }

    [Test]
    public async Task Delete_SomeoneElsesTag_ReturnsFalseAndKeepsIt()
    {
        var theirs = await AddTagAsync("work", SomeoneElse);

        (await _service.DeleteTagAsync(theirs.Id, Me)).Should().BeFalse();
        (await _db.Tags.CountAsync()).Should().Be(1);
    }

    [Test]
    public async Task GetTagsByIds_LeavesOutOtherUsersTags()
    {
        var mine = await AddTagAsync("travel", Me);
        var theirs = await AddTagAsync("work", SomeoneElse);

        var tags = await _service.GetTagsByIdsAsync([mine.Id, theirs.Id], Me);

        tags.Select(t => t.Id).Should().Equal(mine.Id);
    }

    [Test]
    public async Task Associate_ReplacesTheTransactionsTags_AndIgnoresRepeatedIds()
    {
        var travel = await AddTagAsync("travel", Me);
        var food = await AddTagAsync("food", Me);
        _db.TransactionTags.Add(new TransactionTag { TransactionId = 7, TagId = travel.Id });
        await _db.SaveChangesAsync();

        await _service.AssociateTagsWithTransactionAsync(7, [food.Id, food.Id]);

        (await _db.TransactionTags.Where(tt => tt.TransactionId == 7).Select(tt => tt.TagId).ToListAsync())
            .Should().Equal(food.Id);
    }

    [Test]
    public async Task RemoveTags_LeavesOtherTransactionsAlone()
    {
        var travel = await AddTagAsync("travel", Me);
        _db.TransactionTags.AddRange(
            new TransactionTag { TransactionId = 7, TagId = travel.Id },
            new TransactionTag { TransactionId = 8, TagId = travel.Id });
        await _db.SaveChangesAsync();

        await _service.RemoveTagsFromTransactionAsync(7);

        (await _db.TransactionTags.Select(tt => tt.TransactionId).ToListAsync()).Should().Equal(8L);
    }
}
