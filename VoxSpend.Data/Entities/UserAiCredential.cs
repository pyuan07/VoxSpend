using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace VoxSpend.Data.Entities
{
    /// <summary>
    /// A user's own API key for one AI provider. The key is stored only encrypted
    /// (<see cref="EncryptedApiKey"/>) and is never sent back to the client; <see cref="KeyHint"/>
    /// keeps its last characters so the user can tell which key is saved.
    /// </summary>
    public class UserAiCredential
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        public Guid UserId { get; set; }

        /// <summary>AI provider name (openrouter, openai, anthropic, gemini)</summary>
        [Required]
        [StringLength(20)]
        public required string Provider { get; set; }

        /// <summary>The API key, encrypted with the server's ApiKeyEncryption key</summary>
        [Required]
        public required string EncryptedApiKey { get; set; }

        /// <summary>Last characters of the key, e.g. "a1b2"</summary>
        [Required]
        [StringLength(8)]
        public required string KeyHint { get; set; }

        /// <summary>Model to call with this key; null uses the provider's default model</summary>
        [StringLength(128)]
        public string? ModelName { get; set; }

        /// <summary>The provider used when a request doesn't pick one</summary>
        public bool IsDefault { get; set; }

        public DateTimeOffset CreatedAt { get; set; }

        public DateTimeOffset UpdatedAt { get; set; }

        [ForeignKey(nameof(UserId))]
        [JsonIgnore]
        public virtual User User { get; set; } = null!;
    }
}
