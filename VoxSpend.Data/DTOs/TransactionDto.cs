using VoxSpend.Data.Enums;

namespace VoxSpend.Data.DTOs
{
    /// <summary>
    /// Data transfer object for Transaction entity
    /// </summary>
    public class TransactionDto
    {
        public long Id { get; set; }
        public string Description { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public CurrencyCode Currency { get; set; }
        public TransactionType Type { get; set; }
        public DateTimeOffset TransactionDate { get; set; }
        public int CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public int AccountId { get; set; }
        public string AccountName { get; set; } = string.Empty;
        public string? Notes { get; set; }
        public Guid? TransferPairId { get; set; }
        public decimal? ExchangeRate { get; set; }
        public decimal? OriginalAmount { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
        public DateTimeOffset UpdatedAt { get; set; }
    }
}