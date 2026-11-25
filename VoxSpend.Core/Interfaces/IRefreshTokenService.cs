namespace VoxSpend.Core.Interfaces
{
    /// <summary>
    /// Issues, rotates and revokes refresh tokens persisted in the database.
    /// </summary>
    public interface IRefreshTokenService
    {
        /// <summary>
        /// Creates and stores a new refresh token for the user and returns its raw value.
        /// </summary>
        Task<string> IssueAsync(Guid userId);

        /// <summary>
        /// Exchanges a valid refresh token for a new one. The presented token is revoked.
        /// Presenting an already revoked token revokes all of the user's tokens.
        /// </summary>
        /// <exception cref="UnauthorizedAccessException">The token is unknown, expired, or revoked.</exception>
        Task<(Guid UserId, string RefreshToken)> RotateAsync(string refreshToken);

        /// <summary>
        /// Revokes a single token (logout). Unknown or already revoked tokens are ignored.
        /// </summary>
        Task RevokeAsync(string refreshToken);

        /// <summary>
        /// Revokes every active refresh token of the user, e.g. after a password change.
        /// </summary>
        Task RevokeAllForUserAsync(Guid userId);
    }
}
