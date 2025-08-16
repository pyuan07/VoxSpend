using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VoxSpend.Data.Entities
{
    /// <summary>
    /// Represents a transfer operation between accounts
    /// </summary>
    [Table("TransferRecords")]
    public class TransferRecord
    {
        [Key]
        public long Id { get; set; }

        /// <summary>
        /// User who initiated the transfer
        /// </summary>
        [Required]
        public Guid UserId { get; set; }

        /// <summary>
        /// Source account ID
        /// </summary>
        public int FromAccountId { get; set; }

        /// <summary>
        /// Destination account ID
        /// </summary>
        public int ToAccountId { get; set; }

        /// <summary>
        /// Amount in source account currency
        /// </summary>
        [Column(TypeName = "decimal(18,2)")]
        public decimal FromAmount { get; set; }

        /// <summary>
        /// Currency of source account
        /// </summary>
        [Required]
        [MaxLength(3)]
        public string FromCurrency { get; set; } = string.Empty;

        /// <summary>
        /// Amount in destination account currency
        /// </summary>
        [Column(TypeName = "decimal(18,2)")]
        public decimal ToAmount { get; set; }

        /// <summary>
        /// Currency of destination account
        /// </summary>
        [Required]
        [MaxLength(3)]
        public string ToCurrency { get; set; } = string.Empty;

        /// <summary>
        /// Exchange rate used for conversion
        /// </summary>
        [Column(TypeName = "decimal(18,8)")]
        public decimal? ExchangeRate { get; set; }

        /// <summary>
        /// Number of transactions transferred
        /// </summary>
        public int TransactionCount { get; set; }

        /// <summary>
        /// Transfer type (Manual, AccountDeletion, etc.)
        /// </summary>
        [MaxLength(50)]
        public string TransferType { get; set; } = "Manual";

        /// <summary>
        /// Optional description/notes for the transfer
        /// </summary>
        [MaxLength(500)]
        public string? Description { get; set; }

        public DateTimeOffset CreatedAt { get; set; }

        // Navigation properties
        [ForeignKey(nameof(UserId))]
        public User User { get; set; } = null!;

        [ForeignKey(nameof(FromAccountId))]
        public Account FromAccount { get; set; } = null!;

        [ForeignKey(nameof(ToAccountId))]
        public Account ToAccount { get; set; } = null!;
    }
}