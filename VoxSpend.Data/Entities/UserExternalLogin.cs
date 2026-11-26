using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace VoxSpend.Data.Entities
{
    /// <summary>
    /// Links a VoxSpend user to an external OAuth identity provider (e.g., Google, Microsoft).
    /// Supports linking multiple providers to a single user account.
    /// </summary>
    public class UserExternalLogin
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        public Guid UserId { get; set; }

        [Required]
        [StringLength(50)]
        public required string Provider { get; set; }

        [Required]
        [StringLength(100)]
        public required string ProviderUserId { get; set; }

        public DateTimeOffset CreatedAt { get; set; }

        [ForeignKey(nameof(UserId))]
        [JsonIgnore]
        public virtual User User { get; set; } = null!;
    }
}
