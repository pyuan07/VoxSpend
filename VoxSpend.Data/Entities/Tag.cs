using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace VoxSpend.Data.Entities
{
    /// <summary>
    /// Tag entity for organizing and labeling transactions
    /// </summary>
    public class Tag
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string Name { get; set; } = string.Empty;

        [StringLength(200)]
        public string? Description { get; set; }

        [StringLength(20)]
        public string Color { get; set; } = "#6B7280"; // Default gray color

        public Guid UserId { get; set; }

        [ForeignKey(nameof(UserId))]
        [JsonIgnore]
        public virtual User User { get; set; } = null!;

        public DateTimeOffset CreatedAt { get; set; }
        public DateTimeOffset UpdatedAt { get; set; }

        #region Relationships

        /// <summary>
        /// Many-to-many relationship with transactions
        /// </summary>
        [JsonIgnore]
        public virtual ICollection<TransactionTag> TransactionTags { get; set; } = new List<TransactionTag>();

        #endregion
    }

    /// <summary>
    /// Junction table for many-to-many relationship between Transaction and Tag
    /// </summary>
    public class TransactionTag
    {
        [Key]
        public long Id { get; set; }

        public long TransactionId { get; set; }

        [ForeignKey(nameof(TransactionId))]
        [JsonIgnore]
        public virtual Transaction Transaction { get; set; } = null!;

        public int TagId { get; set; }

        [ForeignKey(nameof(TagId))]
        [JsonIgnore]
        public virtual Tag Tag { get; set; } = null!;

        public DateTimeOffset CreatedAt { get; set; }
    }
}