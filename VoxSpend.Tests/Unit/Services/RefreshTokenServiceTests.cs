using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Moq;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Services;
using VoxSpend.Data;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Repositories.Implementations;
using VoxSpend.Data.Interfaces.Repositories;
using VoxSpend.Tests.Helpers;

namespace VoxSpend.Tests.Unit.Services;

[TestFixture]
public class RefreshTokenServiceTests : TestBase
{
    private AppDbContext _context = null!;
    private RefreshTokenService _service = null!;
    private int _tokenCounter;

    [SetUp]
    public override void Setup()
    {
        base.Setup();
        _context = CreateInMemoryDbContext();
        _tokenCounter = 0;

        var tokenService = new Mock<ITokenService>();
        tokenService.Setup(x => x.GenerateRefreshToken()).Returns(() => $"raw-token-{++_tokenCounter}");

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["JwtSettings:RefreshTokenExpirationDays"] = "7" })
            .Build();

        _service = new RefreshTokenService(new Repository<RefreshToken>(_context), tokenService.Object, configuration);
    }

    [TearDown]
    public override void TearDown()
    {
        _context.Dispose();
        base.TearDown();
    }

    [Test]
    public async Task IssueAsync_StoresOnlyHashWithSevenDayExpiry()
    {
        var userId = Guid.NewGuid();

        var raw = await _service.IssueAsync(userId);

        var row = _context.RefreshTokens.Single();
        row.UserId.Should().Be(userId);
        row.TokenHash.Should().NotBe(raw).And.HaveLength(64);
        row.ExpiresAt.Should().BeCloseTo(DateTimeOffset.UtcNow.AddDays(7), TimeSpan.FromMinutes(1));
    }

    [Test]
    public async Task RotateAsync_ValidToken_ReplacesRowAndOldTokenCannotBeReused()
    {
        var userId = Guid.NewGuid();
        var raw = await _service.IssueAsync(userId);

        var rotated = await _service.RotateAsync(raw);

        rotated.Should().NotBeNull();
        rotated!.Value.UserId.Should().Be(userId);
        rotated.Value.NewRefreshToken.Should().NotBe(raw);
        _context.RefreshTokens.Should().HaveCount(1);

        (await _service.RotateAsync(raw)).Should().BeNull();
    }

    [Test]
    public async Task RotateAsync_ExpiredToken_ReturnsNullAndDeletesRow()
    {
        var userId = Guid.NewGuid();
        var raw = await _service.IssueAsync(userId);
        var row = _context.RefreshTokens.Single();
        row.ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(-1);
        await _context.SaveChangesAsync();

        (await _service.RotateAsync(raw)).Should().BeNull();
        _context.RefreshTokens.Should().BeEmpty();
    }

    [Test]
    public async Task RotateAsync_UnknownToken_ReturnsNull()
    {
        (await _service.RotateAsync("never-issued")).Should().BeNull();
    }

    [Test]
    public async Task RevokeAsync_RemovesOnlyThatSession()
    {
        var userId = Guid.NewGuid();
        var first = await _service.IssueAsync(userId);
        var second = await _service.IssueAsync(userId);

        await _service.RevokeAsync(first);

        (await _service.RotateAsync(first)).Should().BeNull();
        (await _service.RotateAsync(second)).Should().NotBeNull();
    }

    [Test]
    public async Task RevokeAllForUserAsync_RemovesEverySessionForThatUserOnly()
    {
        var userId = Guid.NewGuid();
        var otherUserId = Guid.NewGuid();
        await _service.IssueAsync(userId);
        await _service.IssueAsync(userId);
        await _service.IssueAsync(otherUserId);

        await _service.RevokeAllForUserAsync(userId);

        _context.RefreshTokens.Should().ContainSingle().Which.UserId.Should().Be(otherUserId);
    }
}
