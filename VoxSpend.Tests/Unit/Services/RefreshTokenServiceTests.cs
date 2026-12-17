using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Services;
using VoxSpend.Data;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Repositories.Implementations;
using VoxSpend.Tests.Helpers;

namespace VoxSpend.Tests.Unit.Services;

[TestFixture]
public class RefreshTokenServiceTests : TestBase
{
    private string _databaseName = null!;
    private AppDbContext _dbContext = null!;
    private ManualTimeProvider _clock = null!;
    private RefreshTokenService _service = null!;
    private int _tokenCounter;

    [SetUp]
    public override void Setup()
    {
        base.Setup();
        _databaseName = Guid.NewGuid().ToString();
        _dbContext = CreateInMemoryDbContext(_databaseName);
        _clock = new ManualTimeProvider(new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero));
        _service = CreateService(_dbContext);
    }

    [TearDown]
    public override void TearDown()
    {
        _dbContext.Dispose();
        base.TearDown();
    }

    [Test]
    public async Task IssueAsync_StoresOnlyTheHashWithSevenDayExpiry()
    {
        var userId = Guid.NewGuid();

        var raw = await _service.IssueAsync(userId);

        var stored = await _dbContext.RefreshTokens.SingleAsync();
        stored.UserId.Should().Be(userId);
        stored.TokenHash.Should().Be(RefreshTokenService.HashToken(raw));
        stored.TokenHash.Should().NotContain(raw);
        stored.ExpiresAt.Should().Be(_clock.GetUtcNow().AddDays(7));
        stored.RevokedAt.Should().BeNull();
    }

    [Test]
    public async Task RotateAsync_WithValidToken_RevokesOldAndIssuesReplacement()
    {
        var userId = Guid.NewGuid();
        var original = await _service.IssueAsync(userId);

        var (rotatedUserId, replacement) = await _service.RotateAsync(original);

        rotatedUserId.Should().Be(userId);
        replacement.Should().NotBe(original);

        var old = await FindAsync(original);
        old.RevokedAt.Should().NotBeNull();
        old.ReplacedByTokenHash.Should().Be(RefreshTokenService.HashToken(replacement));

        var current = await FindAsync(replacement);
        current.RevokedAt.Should().BeNull();

        // The replacement can itself be rotated
        var act = () => _service.RotateAsync(replacement);
        await act.Should().NotThrowAsync();
    }

    [Test]
    public async Task RotateAsync_WithReusedRevokedToken_RevokesAllOfTheUsersTokens()
    {
        var userId = Guid.NewGuid();
        var otherUserId = Guid.NewGuid();
        var stolen = await _service.IssueAsync(userId);
        var (_, legitimate) = await _service.RotateAsync(stolen);
        var otherDevice = await _service.IssueAsync(userId);
        var otherUsersToken = await _service.IssueAsync(otherUserId);
        _clock.Advance(RefreshTokenService.RotationGracePeriod + TimeSpan.FromSeconds(1));

        var reuse = () => _service.RotateAsync(stolen);

        await reuse.Should().ThrowAsync<UnauthorizedAccessException>();
        (await FindAsync(legitimate)).RevokedAt.Should().NotBeNull();
        (await FindAsync(otherDevice)).RevokedAt.Should().NotBeNull();
        (await FindAsync(otherUsersToken)).RevokedAt.Should().BeNull();

        var useLegitimate = () => _service.RotateAsync(legitimate);
        await useLegitimate.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Test]
    public async Task RotateAsync_OldTokenRightAfterRotationWithUnusedReplacement_RotatesAgainWithoutRevokingOthers()
    {
        // The browser sent a refresh but never received the response (page reloaded): it still holds the old cookie
        var userId = Guid.NewGuid();
        var old = await _service.IssueAsync(userId);
        var (_, lost) = await _service.RotateAsync(old);
        var otherDevice = await _service.IssueAsync(userId);
        _clock.Advance(TimeSpan.FromSeconds(5));

        var (rotatedUserId, fresh) = await _service.RotateAsync(old);

        rotatedUserId.Should().Be(userId);
        fresh.Should().NotBe(lost);
        (await FindAsync(lost)).RevokedAt.Should().NotBeNull();
        (await FindAsync(lost)).ReplacedByTokenHash.Should().Be(RefreshTokenService.HashToken(fresh));
        (await FindAsync(fresh)).RevokedAt.Should().BeNull();
        (await FindAsync(otherDevice)).RevokedAt.Should().BeNull();
    }

    [Test]
    public async Task RotateAsync_GracePeriodRaceLost_ThrowsConcurrentRefreshExceptionWithoutRevokingUser()
    {
        var userId = Guid.NewGuid();
        var now = _clock.GetUtcNow();
        var oldHash = RefreshTokenService.HashToken("old-raw");
        var replacementHash = RefreshTokenService.HashToken("replacement-raw");

        var oldToken = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            TokenHash = oldHash,
            CreatedAt = now.AddSeconds(-10),
            ExpiresAt = now.AddDays(7),
            RevokedAt = now.AddSeconds(-2),
            ReplacedByTokenHash = replacementHash
        };
        var replacementToken = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            TokenHash = replacementHash,
            CreatedAt = now.AddSeconds(-2),
            ExpiresAt = now.AddDays(7)
        };

        var repo = new Mock<VoxSpend.Data.Interfaces.Repositories.IRefreshTokenRepository>();
        repo.Setup(r => r.GetByHashAsync(oldHash)).ReturnsAsync(oldToken);
        repo.Setup(r => r.GetByHashAsync(replacementHash)).ReturnsAsync(replacementToken);
        repo.Setup(r => r.TryRotateAsync(replacementToken, It.IsAny<RefreshToken>())).ReturnsAsync(false);

        var tokenService = new Mock<ITokenService>();
        tokenService.Setup(t => t.GenerateRefreshToken()).Returns("next-raw");

        var service = new RefreshTokenService(repo.Object, tokenService.Object, _clock, NullLogger<RefreshTokenService>.Instance);

        var act = () => service.RotateAsync("old-raw");

        await act.Should().ThrowAsync<VoxSpend.Core.Exceptions.ConcurrentRefreshException>();
        repo.Verify(r => r.RevokeAllForUserAsync(It.IsAny<Guid>(), It.IsAny<DateTimeOffset>()), Times.Never);
    }

    [Test]
    public async Task RotateAsync_OldTokenAfterItsReplacementWasUsed_RevokesAllOfTheUsersTokens()
    {
        var userId = Guid.NewGuid();
        var stolen = await _service.IssueAsync(userId);
        var (_, legitimate) = await _service.RotateAsync(stolen);
        var (_, current) = await _service.RotateAsync(legitimate);

        var reuse = () => _service.RotateAsync(stolen);

        await reuse.Should().ThrowAsync<UnauthorizedAccessException>();
        (await FindAsync(current)).RevokedAt.Should().NotBeNull();
    }

    [Test]
    public async Task RotateAsync_LoggedOutTokenWithinTheGracePeriod_IsStillRejected()
    {
        var raw = await _service.IssueAsync(Guid.NewGuid());
        await _service.RevokeAsync(raw);

        var act = () => _service.RotateAsync(raw);

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Test]
    public async Task RotateAsync_OldTokenAfterPasswordChangeRevokedEverything_IsRejected()
    {
        var userId = Guid.NewGuid();
        var old = await _service.IssueAsync(userId);
        await _service.RotateAsync(old);
        await _service.RevokeAllForUserAsync(userId);

        var act = () => _service.RotateAsync(old);

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Test]
    public async Task RotateAsync_WithExpiredToken_Throws()
    {
        var raw = await _service.IssueAsync(Guid.NewGuid());
        _clock.Advance(TimeSpan.FromDays(7));

        var act = () => _service.RotateAsync(raw);

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Test]
    public async Task RotateAsync_WithUnknownToken_Throws()
    {
        await _service.IssueAsync(Guid.NewGuid());

        var act = () => _service.RotateAsync("not-a-real-token");

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Test]
    public async Task RevokeAsync_OnLogout_TokenCanNoLongerBeRotated()
    {
        var raw = await _service.IssueAsync(Guid.NewGuid());

        await _service.RevokeAsync(raw);

        (await FindAsync(raw)).RevokedAt.Should().NotBeNull();
        var act = () => _service.RotateAsync(raw);
        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Test]
    public async Task RevokeAsync_WithUnknownToken_DoesNothing()
    {
        var act = () => _service.RevokeAsync("not-a-real-token");

        await act.Should().NotThrowAsync();
    }

    [Test]
    public async Task RevokeAllForUserAsync_RevokesOnlyThatUsersTokens()
    {
        var userId = Guid.NewGuid();
        var first = await _service.IssueAsync(userId);
        var second = await _service.IssueAsync(userId);
        var otherUsers = await _service.IssueAsync(Guid.NewGuid());

        await _service.RevokeAllForUserAsync(userId);

        (await FindAsync(first)).RevokedAt.Should().NotBeNull();
        (await FindAsync(second)).RevokedAt.Should().NotBeNull();
        (await FindAsync(otherUsers)).RevokedAt.Should().BeNull();
    }

    [Test]
    public async Task IssueAsync_DeletesTheUsersExpiredTokens()
    {
        var userId = Guid.NewGuid();
        var expired = await _service.IssueAsync(userId);
        var otherUsersExpired = await _service.IssueAsync(Guid.NewGuid());
        _clock.Advance(TimeSpan.FromDays(8));

        await _service.IssueAsync(userId);

        var hashes = await _dbContext.RefreshTokens.Select(t => t.TokenHash).ToListAsync();
        hashes.Should().NotContain(RefreshTokenService.HashToken(expired));
        hashes.Should().Contain(RefreshTokenService.HashToken(otherUsersExpired));
        hashes.Should().HaveCount(2);
    }

    [Test]
    public async Task RotateAsync_WhenAnotherRequestRotatedTheSameTokenFirst_Throws()
    {
        var raw = await _service.IssueAsync(Guid.NewGuid());

        // Two requests load the same token in their own DbContext before either saves
        using var firstContext = CreateInMemoryDbContext(_databaseName);
        using var secondContext = CreateInMemoryDbContext(_databaseName);
        var firstRepository = new RefreshTokenRepository(firstContext);
        var secondRepository = new RefreshTokenRepository(secondContext);
        var hash = RefreshTokenService.HashToken(raw);
        var seenByFirst = (await firstRepository.GetByHashAsync(hash))!;
        var seenBySecond = (await secondRepository.GetByHashAsync(hash))!;

        var firstReplacement = NewToken(seenByFirst.UserId);
        var firstWon = await firstRepository.TryRotateAsync(seenByFirst, firstReplacement);
        var secondWon = await secondRepository.TryRotateAsync(seenBySecond, NewToken(seenBySecond.UserId));

        firstWon.Should().BeTrue();
        secondWon.Should().BeFalse();
        (await FindAsync(raw)).ReplacedByTokenHash.Should().Be(firstReplacement.TokenHash);
    }

    [Test]
    public async Task DeleteExpiredForUserAsync_WhenAnotherRequestDeletesTheRowsFirst_DoesNotThrowOrLeavePendingDeletes()
    {
        var userId = Guid.NewGuid();
        await _service.IssueAsync(userId);
        _clock.Advance(TimeSpan.FromDays(8));

        // Another request deletes the same expired rows between our read and our save
        var interceptor = new DeleteRowsBeforeSaveInterceptor(_databaseName);
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(_databaseName)
            .AddInterceptors(interceptor)
            .Options;
        using var racingContext = new AppDbContext(options);
        var repository = new RefreshTokenRepository(racingContext);

        var deleted = await repository.DeleteExpiredForUserAsync(userId, _clock.GetUtcNow());

        interceptor.Fired.Should().BeTrue();
        deleted.Should().Be(0);
        racingContext.ChangeTracker.Entries<RefreshToken>().Should().BeEmpty();
        var laterSave = () => racingContext.SaveChangesAsync();
        await laterSave.Should().NotThrowAsync();
    }

    [Test]
    public async Task RevokeAsync_WhenTokenWasRotated_RevokesGracePeriodDescendantChainAndHandlesCycles()
    {
        var userId = Guid.NewGuid();
        var now = _clock.GetUtcNow();
        var rootRaw = "raw-root";
        var childRaw = "raw-child";
        var grandChildRaw = "raw-grandchild";
        var rootHash = RefreshTokenService.HashToken(rootRaw);
        var childHash = RefreshTokenService.HashToken(childRaw);
        var grandChildHash = RefreshTokenService.HashToken(grandChildRaw);

        await _dbContext.RefreshTokens.AddRangeAsync(
            new RefreshToken
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                TokenHash = rootHash,
                CreatedAt = now.AddSeconds(-10),
                ExpiresAt = now.AddDays(7),
                RevokedAt = now.AddSeconds(-5),
                ReplacedByTokenHash = childHash
            },
            new RefreshToken
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                TokenHash = childHash,
                CreatedAt = now.AddSeconds(-5),
                ExpiresAt = now.AddDays(7),
                RevokedAt = null,
                ReplacedByTokenHash = null
            });
        await _dbContext.SaveChangesAsync();

        await _service.RevokeAsync(rootRaw);

        var child = await FindAsync(childRaw);
        child.RevokedAt.Should().NotBeNull();

        // Cycle check where all nodes in the cycle are already revoked
        var cycleAHash = RefreshTokenService.HashToken("cycle-a");
        await _dbContext.RefreshTokens.AddAsync(new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            TokenHash = grandChildHash,
            CreatedAt = now,
            ExpiresAt = now.AddDays(7),
            RevokedAt = now,
            ReplacedByTokenHash = cycleAHash
        });
        await _dbContext.RefreshTokens.AddAsync(new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            TokenHash = cycleAHash,
            CreatedAt = now,
            ExpiresAt = now.AddDays(7),
            RevokedAt = now,
            ReplacedByTokenHash = grandChildHash
        });
        await _dbContext.SaveChangesAsync();

        await _service.Invoking(s => s.RevokeAsync(grandChildRaw)).Should().NotThrowAsync();
    }

    [Test]
    public async Task IssueAsync_RespectsConfiguredRefreshTokenExpirationDays()
    {
        var userId = Guid.NewGuid();
        var tokenService = new Mock<ITokenService>();
        tokenService.Setup(t => t.GenerateRefreshToken()).Returns("raw-custom-exp");
        var config = new Microsoft.Extensions.Configuration.ConfigurationManager();
        config["JwtSettings:RefreshTokenExpirationDays"] = "14";
        var customService = new RefreshTokenService(
            new RefreshTokenRepository(_dbContext),
            tokenService.Object,
            _clock,
            NullLogger<RefreshTokenService>.Instance,
            config);

        await customService.IssueAsync(userId);

        var stored = await FindAsync("raw-custom-exp");
        stored.ExpiresAt.Should().Be(_clock.GetUtcNow().AddDays(14));
    }

    private RefreshTokenService CreateService(AppDbContext dbContext)
    {
        var tokenService = new Mock<ITokenService>();
        tokenService.Setup(t => t.GenerateRefreshToken())
            .Returns(() => $"raw-token-{Interlocked.Increment(ref _tokenCounter)}");

        return new RefreshTokenService(
            new RefreshTokenRepository(dbContext),
            tokenService.Object,
            _clock,
            NullLogger<RefreshTokenService>.Instance);
    }

    private RefreshToken NewToken(Guid userId)
    {
        var now = _clock.GetUtcNow();
        return new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            TokenHash = RefreshTokenService.HashToken(Guid.NewGuid().ToString()),
            CreatedAt = now,
            ExpiresAt = now.AddDays(7)
        };
    }

    private async Task<RefreshToken> FindAsync(string rawToken)
    {
        var hash = RefreshTokenService.HashToken(rawToken);
        return await _dbContext.RefreshTokens.AsNoTracking().SingleAsync(t => t.TokenHash == hash);
    }

    private sealed class ManualTimeProvider : TimeProvider
    {
        private DateTimeOffset _now;

        public ManualTimeProvider(DateTimeOffset now) => _now = now;

        public override DateTimeOffset GetUtcNow() => _now;

        public void Advance(TimeSpan by) => _now = _now.Add(by);
    }

    private sealed class DeleteRowsBeforeSaveInterceptor : SaveChangesInterceptor
    {
        private readonly string _databaseName;

        public DeleteRowsBeforeSaveInterceptor(string databaseName) => _databaseName = databaseName;

        public bool Fired { get; private set; }

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            var pendingDeletes = eventData.Context!.ChangeTracker.Entries<RefreshToken>()
                .Where(e => e.State == EntityState.Deleted)
                .Select(e => e.Entity.Id)
                .ToList();

            if (!Fired && pendingDeletes.Count > 0)
            {
                Fired = true;
                using var otherContext = CreateInMemoryDbContext(_databaseName);
                otherContext.RefreshTokens.RemoveRange(
                    otherContext.RefreshTokens.Where(t => pendingDeletes.Contains(t.Id)));
                await otherContext.SaveChangesAsync(cancellationToken);
            }

            return result;
        }
    }
}
