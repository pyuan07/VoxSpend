namespace VoxSpend.Data.Entities
{
    /// <summary>
    /// A refresh token issued to a user. Only a SHA-256 hash of the token is stored;
    /// the raw value lives solely in the client's HTTP-only cookie.
    /// </summary>
    public class RefreshToken
    {
        public Guid Id { get; set; }

        public Guid UserId { get; set; }

        /// <summary>
        /// Lowercase hex SHA-256 hash of the raw token (64 chars).
        /// </summary>
        public string TokenHash { get; set; } = string.Empty;

        public DateTimeOffset CreatedAt { get; set; }

        public DateTimeOffset ExpiresAt { get; set; }

        /// <summary>
        /// Set when the token is rotated, logged out, or revoked because of reuse or a password change.
        /// Also used as a concurrency token so two requests cannot both rotate the same token.
        /// </summary>
        public DateTimeOffset? RevokedAt { get; set; }

        /// <summary>
        /// Hash of the token that replaced this one on rotation, if any.
        /// </summary>
        public string? ReplacedByTokenHash { get; set; }
    }
}
