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
        public int AccountId { get; set; }
        public string? AccountName { get; set; }
        public string? Notes { get; set; }

        // Voice Processing Fields
        public string? OriginalVoiceText { get; set; }
        public string? ProcessedText { get; set; }
        public string? VoiceProvider { get; set; }
        public bool IsVoiceGenerated { get; set; } = false;

        // Enhanced Transaction Fields
        public string? MerchantName { get; set; }
        public string? Location { get; set; }
        public List<TagDto> Tags { get; set; } = new List<TagDto>();

        // Receipt Processing - Keep for future use
        public string? ReceiptImageUrl { get; set; }
        public string? ReceiptOcrText { get; set; }

        // Transfer Fields
        public Guid? TransferPairId { get; set; }
        public decimal? ExchangeRate { get; set; }
        public decimal? OriginalAmount { get; set; }
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public CurrencyCode? OriginalCurrency { get; set; }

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
        public DateTimeOffset TransactionDate { get; set; }
        public int CategoryId { get; set; }
        public int AccountId { get; set; }
        public string? Notes { get; set; }

        // Voice Processing Fields (for creation)
        public string? OriginalVoiceText { get; set; }
        public string? ProcessedText { get; set; }
        public string? VoiceProvider { get; set; }
        public bool IsVoiceGenerated { get; set; } = false;

        // Enhanced Fields
        public string? MerchantName { get; set; }
        public string? Location { get; set; }
        public List<int> TagIds { get; set; } = new List<int>();

        // Receipt Processing - Keep for future use
        public string? ReceiptImageUrl { get; set; }
        public string? ReceiptOcrText { get; set; }

        // Transfer Fields
        public Guid? TransferPairId { get; set; }
        public decimal? ExchangeRate { get; set; }
        public decimal? OriginalAmount { get; set; }
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public CurrencyCode? OriginalCurrency { get; set; }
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
        public int AccountId { get; set; }
        public string? Notes { get; set; }

        // Voice Processing Fields (updatable)
        public string? OriginalVoiceText { get; set; }
        public string? ProcessedText { get; set; }
        public string? VoiceProvider { get; set; }
        public bool IsVoiceGenerated { get; set; } = false;

        // Enhanced Fields (updatable)
        public string? MerchantName { get; set; }
        public string? Location { get; set; }
        public List<int> TagIds { get; set; } = new List<int>();

        // Receipt Processing - Keep for future use
        public string? ReceiptImageUrl { get; set; }
        public string? ReceiptOcrText { get; set; }
        
        // Transfer Fields
        public Guid? TransferPairId { get; set; }
        public decimal? ExchangeRate { get; set; }
        public decimal? OriginalAmount { get; set; }
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public CurrencyCode? OriginalCurrency { get; set; }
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
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public string SortBy { get; set; } = "TransactionDate";
        public bool SortDescending { get; set; } = true;
    }
}