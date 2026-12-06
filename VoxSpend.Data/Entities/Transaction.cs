using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;
using VoxSpend.Data.Enums;

namespace VoxSpend.Data.Entities
{
    /// <summary>
    /// Represents an Transaction record
    /// </summary>
    public class Transaction
    {
        [Key]
        public long Id { get; set; }

        [Required]
        public Guid UserId { get; set; }

        [Required]
        [StringLength(200)]
        public required string Description { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }

        [Required]
        [StringLength(3)]
        public CurrencyCode Currency { get; set; }

        [Required]
        public TransactionType Type { get; set; }

        [Required]
        public DateTimeOffset TransactionDate { get; set; }

        [Required]
        public int CategoryId { get; set; }

        [ForeignKey("CategoryId")]
        [JsonIgnore]
        public virtual Category Category { get; set; } = null!;

        [Required]
        public int AccountId { get; set; }

        [ForeignKey("AccountId")]
        [JsonIgnore]
        public virtual Account Account { get; set; } = null!;
        

        /// <summary>
        /// Many-to-many relationship with Tags
        /// </summary>
        [JsonIgnore]
        public virtual ICollection<TransactionTag> TransactionTags { get; set; } = new List<TransactionTag>();

        [StringLength(500)]
        public string? Notes { get; set; }

        // Voice Processing Fields
        [StringLength(2000)]
        public string? OriginalVoiceText { get; set; }
        
        [StringLength(2000)] 
        public string? ProcessedText { get; set; }
        
        
        [StringLength(50)]
        public string? VoiceProvider { get; set; }
        
        
        public bool IsVoiceGenerated { get; set; } = false;

        // Recurring Transaction Fields
        public bool IsFromRecurring { get; set; } = false;
        public long? RecurringTransactionId { get; set; }

        // Enhanced Transaction Fields
        [StringLength(200)]
        public string? MerchantName { get; set; }
        
        
        [StringLength(200)]
        public string? Location { get; set; }
        
        
        // Receipt Processing
        [StringLength(500)]
        public string? ReceiptImageUrl { get; set; }
        
        [StringLength(2000)]
        public string? ReceiptOcrText { get; set; }

        // Transfer Fields
        public Guid? TransferPairId { get; set; } // Links transfer transactions together
        
        [Column(TypeName = "decimal(10,6)")]
        public decimal? ExchangeRate { get; set; } // For currency conversion
        
        [Column(TypeName = "decimal(18,2)")]
        public decimal? OriginalAmount { get; set; } // Amount before conversion (transaction amount)
        
        [StringLength(3)]
        public CurrencyCode? OriginalCurrency { get; set; } // Currency before conversion (transaction currency)

        public DateTimeOffset CreatedAt { get; set; }
        public DateTimeOffset UpdatedAt { get; set; }

        // Note: Transfer type checks can be done directly with Type == TransactionType.TransferOut/TransferIn
    }
}