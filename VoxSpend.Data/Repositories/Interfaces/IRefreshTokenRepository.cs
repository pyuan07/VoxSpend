using VoxSpend.Data.Entities;

namespace VoxSpend.Data.Interfaces.Repositories
{
    /// <summary>
    /// Persistence for refresh tokens. Tokens are looked up by their SHA-256 hash only.
    /// </summary>
    public interface IRefreshTokenRepository
    {
        Task AddAsync(RefreshToken token);

        Task<RefreshToken?> GetByHashAsync(string tokenHash);

        /// <summary>
        /// Revokes <paramref name="current"/> and stores <paramref name="replacement"/> in one save.
        /// Returns false if another request revoked <paramref name="current"/> first.
        /// </summary>
        Task<bool> TryRotateAsync(RefreshToken current, RefreshToken replacement);

        /// <summary>
        /// Revokes a single token. Returns false if it was already revoked.
        /// </summary>
        Task<bool> TryRevokeAsync(RefreshToken token, DateTimeOffset revokedAt);

        /// <summary>
        /// Revokes every token of the user that is not yet revoked. Returns the number revoked.
        /// </summary>
        Task<int> RevokeAllForUserAsync(Guid userId, DateTimeOffset revokedAt);

        /// <summary>
        /// Deletes the user's tokens that expired at or before <paramref name="now"/>.
        /// Best-effort: returns 0 without throwing if a concurrent request deleted them first.
        /// </summary>
        Task<int> DeleteExpiredForUserAsync(Guid userId, DateTimeOffset now);
    }
}
