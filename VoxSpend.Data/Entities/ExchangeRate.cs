using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VoxSpend.Data.Entities
{
    /// <summary>
    /// Represents exchange rates between different currencies
    /// </summary>
    [Table("ExchangeRates")]
    public class ExchangeRate
    {
        [Key]
        public int Id { get; set; }

        /// <summary>
        /// Base currency code (e.g., "USD")
        /// </summary>
        [Required]
        [MaxLength(3)]
        public string FromCurrency { get; set; } = string.Empty;

        /// <summary>
        /// Target currency code (e.g., "EUR")
        /// </summary>
        [Required]
        [MaxLength(3)]
        public string ToCurrency { get; set; } = string.Empty;

        /// <summary>
        /// Exchange rate from base to target currency
        /// </summary>
        [Column(TypeName = "decimal(18,8)")]
        public decimal Rate { get; set; }

        /// <summary>
        /// Date when this rate was fetched
        /// </summary>
        public DateTimeOffset FetchedAt { get; set; }

        /// <summary>
        /// Source of the exchange rate (e.g., "fixer.io")
        /// </summary>
        [MaxLength(50)]
        public string Source { get; set; } = string.Empty;

        /// <summary>
        /// Whether this rate is active and should be used
        /// </summary>
        public bool IsActive { get; set; } = true;

        public DateTimeOffset CreatedAt { get; set; }
        public DateTimeOffset UpdatedAt { get; set; }
    }
}