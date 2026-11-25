using Microsoft.EntityFrameworkCore;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Interfaces.Repositories;

namespace VoxSpend.Data.Repositories.Implementations
{
    public class RefreshTokenRepository : IRefreshTokenRepository
    {
        private const int MaxRevokeAttempts = 3;

        private readonly AppDbContext _dbContext;

        public RefreshTokenRepository(AppDbContext dbContext)
        {
            _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        }

        public async Task AddAsync(RefreshToken token)
        {
            _dbContext.RefreshTokens.Add(token);
            await _dbContext.SaveChangesAsync();
        }

        public Task<RefreshToken?> GetByHashAsync(string tokenHash)
        {
            return _dbContext.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == tokenHash);
        }

        public async Task<bool> TryRotateAsync(RefreshToken current, RefreshToken replacement)
        {
            current.RevokedAt = replacement.CreatedAt;
            current.ReplacedByTokenHash = replacement.TokenHash;
            _dbContext.RefreshTokens.Add(replacement);

            try
            {
                await _dbContext.SaveChangesAsync();
                return true;
            }
            catch (DbUpdateConcurrencyException)
            {
                // Another request rotated or revoked this token first.
                _dbContext.Entry(replacement).State = EntityState.Detached;
                await _dbContext.Entry(current).ReloadAsync();
                return false;
            }
        }

        public async Task<bool> TryRevokeAsync(RefreshToken token, DateTimeOffset revokedAt)
        {
            if (token.RevokedAt != null)
            {
                return false;
            }

            token.RevokedAt = revokedAt;

            try
            {
                await _dbContext.SaveChangesAsync();
                return true;
            }
            catch (DbUpdateConcurrencyException)
            {
                await _dbContext.Entry(token).ReloadAsync();
                return false;
            }
        }

        public async Task<int> RevokeAllForUserAsync(Guid userId, DateTimeOffset revokedAt)
        {
            var active = await _dbContext.RefreshTokens
                .Where(t => t.UserId == userId && t.RevokedAt == null)
                .ToListAsync();

            foreach (var token in active)
            {
                token.RevokedAt = revokedAt;
            }

            for (var attempt = 1; attempt < MaxRevokeAttempts; attempt++)
            {
                try
                {
                    await _dbContext.SaveChangesAsync();
                    return active.Count(t => t.RevokedAt == revokedAt);
                }
                catch (DbUpdateConcurrencyException ex)
                {
                    // Tokens revoked concurrently by another request are already revoked:
                    // take their stored values and save the rest again.
                    foreach (var entry in ex.Entries)
                    {
                        await entry.ReloadAsync();
                    }
                }
            }

            // Last attempt: a further conflict is propagated to the caller.
            await _dbContext.SaveChangesAsync();
            return active.Count(t => t.RevokedAt == revokedAt);
        }

        public async Task<int> DeleteExpiredForUserAsync(Guid userId, DateTimeOffset now)
        {
            var expired = await _dbContext.RefreshTokens
                .Where(t => t.UserId == userId && t.ExpiresAt <= now)
                .ToListAsync();

            if (expired.Count == 0)
            {
                return 0;
            }

            _dbContext.RefreshTokens.RemoveRange(expired);
            try
            {
                await _dbContext.SaveChangesAsync();
                return expired.Count;
            }
            catch (DbUpdateConcurrencyException)
            {
                // A concurrent request for the same user deleted some of these rows first.
                // Cleanup is best-effort: it must not fail a login or a completed rotation,
                // and the pending deletes must not resurface in the caller's next save.
                foreach (var token in expired)
                {
                    _dbContext.Entry(token).State = EntityState.Detached;
                }
                return 0;
            }
        }
    }
}
