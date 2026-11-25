namespace VoxSpend.Core.Interfaces
{
    /// <summary>
    /// Issues, rotates and revokes refresh tokens persisted in the database,
    /// so sessions survive restarts and work across multiple instances.
    /// </summary>
    public interface IRefreshTokenService
    {
        /// <summary>
        /// Creates and stores a new refresh token for the user and returns the raw token.
        /// </summary>
        Task<string> IssueAsync(Guid userId);

        /// <summary>
        /// Validates and consumes a refresh token. Returns the owning user id and a replacement token,
        /// or null when the token is unknown or expired.
        /// </summary>
        Task<(Guid UserId, string NewRefreshToken)?> RotateAsync(string refreshToken);

        /// <summary>
        /// Revokes a single refresh token (logout). Unknown tokens are ignored.
        /// </summary>
        Task RevokeAsync(string refreshToken);

        /// <summary>
        /// Revokes every refresh token for the user (e.g. after a password change).
        /// </summary>
        Task RevokeAllForUserAsync(Guid userId);
    }
}
