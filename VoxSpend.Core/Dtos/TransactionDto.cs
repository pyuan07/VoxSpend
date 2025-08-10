using System.Text.Json.Serialization;
using VoxSpend.Data.Enums;

namespace VoxSpend.Core.DTOs
{
    /// <summary>
    /// Data transfer object for Transaction entity
    /// </summary>
    public class TransactionDto
    {
        public long Id { get; set; }
        public string Description { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public CurrencyCode Currency { get; set; }
        public DateTimeOffset TransactionDate { get; set; }
        public TransactionType Type { get; set; }
        public int CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public string CategoryIcon { get; set; } = string.Empty;
        public string CategoryColor { get; set; } = string.Empty;
        public string CategorySymbol { get; set; } = string.Empty;
        public string? Notes { get; set; }

        // Voice Processing Fields
        public string? OriginalVoiceText { get; set; }
        public string? ProcessedText { get; set; }
        public string? VoiceProvider { get; set; }
        public string? ProcessingErrors { get; set; }
        public bool IsVoiceGenerated { get; set; } = false;

        // Enhanced Transaction Fields
        public string? MerchantName { get; set; }
        public decimal? TaxAmount { get; set; }
        public string? Location { get; set; }
        public List<TagDto> Tags { get; set; } = new List<TagDto>();
        public long? ParentTransactionId { get; set; }

        // Receipt Processing
        public string? ReceiptImageUrl { get; set; }
        public string? ReceiptOcrText { get; set; }

        public DateTimeOffset CreatedAt { get; set; }
        public DateTimeOffset UpdatedAt { get; set; }
    }

    /// <summary>
    /// DTO for creating a new transaction
    /// </summary>
    public class CreateTransactionDto
    {
        public string Description { get; set; } = string.Empty;
        public decimal Amount { get; set; }

        [JsonConverter(typeof(JsonStringEnumConverter))]
        public CurrencyCode Currency { get; set; }
        public TransactionType Type { get; set; }
        public DateTimeOffset TransactionDate { get; set; } = DateTimeOffset.UtcNow;
        public int CategoryId { get; set; }
        public string? Notes { get; set; }

        // Voice Processing Fields (for creation)
        public string? OriginalVoiceText { get; set; }
        public string? ProcessedText { get; set; }
        public string? VoiceProvider { get; set; }
        public string? ProcessingErrors { get; set; }
        public bool IsVoiceGenerated { get; set; } = false;

        // Enhanced Fields
        public string? MerchantName { get; set; }
        public decimal? TaxAmount { get; set; }
        public string? Location { get; set; }
        public List<int> TagIds { get; set; } = new List<int>();
        public long? ParentTransactionId { get; set; }

        // Receipt Processing
        public string? ReceiptImageUrl { get; set; }
        public string? ReceiptOcrText { get; set; }
    }

    /// <summary>
    /// DTO for updating an existing transaction
    /// </summary>
    public class UpdateTransactionDto
    {
        public string Description { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public CurrencyCode Currency { get; set; }
        public TransactionType Type { get; set; }
        public DateTimeOffset TransactionDate { get; set; }
        public int CategoryId { get; set; }
        public string? Notes { get; set; }

        // Enhanced Fields (updatable)
        public string? MerchantName { get; set; }
        public decimal? TaxAmount { get; set; }
        public string? Location { get; set; }
        public List<int> TagIds { get; set; } = new List<int>();
        public long? ParentTransactionId { get; set; }

        // Receipt Processing
        public string? ReceiptImageUrl { get; set; }
        public string? ReceiptOcrText { get; set; }
    }

    /// <summary>
    /// DTO for transaction filters
    /// </summary>
    public class TransactionFilterDto
    {
        public DateTimeOffset? StartDate { get; set; }
        public DateTimeOffset? EndDate { get; set; }
        public int? CategoryId { get; set; }
        public TransactionType? Type { get; set; }
        public string? Currency { get; set; }
        public decimal? MinAmount { get; set; }
        public decimal? MaxAmount { get; set; }
        public string? SearchTerm { get; set; }
        public bool? IsVoiceGenerated { get; set; }
        public string? MerchantName { get; set; }
        public long? ParentTransactionId { get; set; }
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public string SortBy { get; set; } = "TransactionDate";
        public bool SortDescending { get; set; } = true;
    }
}
