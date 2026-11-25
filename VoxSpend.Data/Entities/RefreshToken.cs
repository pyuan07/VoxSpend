using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VoxSpend.Data.Entities
{
    /// <summary>
    /// An active refresh-token session. Only the SHA-256 hash of the token is stored;
    /// a row is deleted when the token is rotated, revoked, or found expired.
    /// </summary>
    [Table("RefreshTokens")]
    public class RefreshToken
    {
        [Key]
        public Guid Id { get; set; }

        public Guid UserId { get; set; }

        /// <summary>
        /// Lowercase hex SHA-256 of the raw token (64 chars)
        /// </summary>
        [Required]
        [MaxLength(64)]
        public string TokenHash { get; set; } = string.Empty;

        public DateTimeOffset CreatedAt { get; set; }

        public DateTimeOffset ExpiresAt { get; set; }

        public User? User { get; set; }
    }
}
