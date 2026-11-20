using System.ComponentModel.DataAnnotations;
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
        [Required(ErrorMessage = "Description is required")]
        [StringLength(200, MinimumLength = 1, ErrorMessage = "Description must be between 1 and 200 characters")]
        public string Description { get; set; } = string.Empty;

        [Required(ErrorMessage = "Amount is required")]
        [Range(0.01, 999999999.99, ErrorMessage = "Amount must be between 0.01 and 999,999,999.99")]
        public decimal Amount { get; set; }

        [Required(ErrorMessage = "Currency is required")]
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public CurrencyCode Currency { get; set; }

        [Required(ErrorMessage = "Transaction type is required")]
        public TransactionType Type { get; set; }

        [Required(ErrorMessage = "Transaction date is required")]
        [JsonPropertyName("transactionDate")]
        public DateTimeOffset Date { get; set; }

        [Required(ErrorMessage = "Category ID is required")]
        [Range(1, int.MaxValue, ErrorMessage = "Category ID must be a positive integer")]
        public int CategoryId { get; set; }

        [Required(ErrorMessage = "Account ID is required")]
        [Range(1, int.MaxValue, ErrorMessage = "Account ID must be a positive integer")]
        public int AccountId { get; set; }

        [StringLength(500, ErrorMessage = "Notes cannot exceed 500 characters")]
        public string? Notes { get; set; }

        // Voice Processing Fields (for creation)
        [StringLength(2000, ErrorMessage = "Original voice text cannot exceed 2000 characters")]
        public string? OriginalVoiceText { get; set; }

        [StringLength(2000, ErrorMessage = "Processed text cannot exceed 2000 characters")]
        public string? ProcessedText { get; set; }

        [StringLength(50, ErrorMessage = "Voice provider cannot exceed 50 characters")]
        public string? VoiceProvider { get; set; }

        public bool IsVoiceGenerated { get; set; } = false;

        /// <summary>How sure the AI was about an extracted transaction (0–1). Only used to flag drafts for review; not saved.</summary>
        public double? Confidence { get; set; }

        // Recurring Transaction Fields
        public bool IsFromRecurring { get; set; } = false;
        public long? RecurringTransactionId { get; set; }

        // Enhanced Fields
        [StringLength(200, ErrorMessage = "Merchant name cannot exceed 200 characters")]
        public string? MerchantName { get; set; }

        [StringLength(200, ErrorMessage = "Location cannot exceed 200 characters")]
        public string? Location { get; set; }

        public List<int> TagIds { get; set; } = new List<int>();

        // Receipt Processing - Keep for future use
        [StringLength(500, ErrorMessage = "Receipt image URL cannot exceed 500 characters")]
        [Url(ErrorMessage = "Receipt image URL must be a valid URL")]
        public string? ReceiptImageUrl { get; set; }

        [StringLength(2000, ErrorMessage = "Receipt OCR text cannot exceed 2000 characters")]
        public string? ReceiptOcrText { get; set; }

        // Transfer Fields
        public Guid? TransferPairId { get; set; }

        [Range(0.000001, 999999, ErrorMessage = "Exchange rate must be between 0.000001 and 999,999")]
        public decimal? ExchangeRate { get; set; }

        [Range(0.01, 999999999.99, ErrorMessage = "Original amount must be between 0.01 and 999,999,999.99")]
        public decimal? OriginalAmount { get; set; }

        [JsonConverter(typeof(JsonStringEnumConverter))]
        public CurrencyCode? OriginalCurrency { get; set; }
    }

    /// <summary>
    /// DTO for updating an existing transaction
    /// </summary>
    public class UpdateTransactionDto
    {
        [Required(ErrorMessage = "Description is required")]
        [StringLength(200, MinimumLength = 1, ErrorMessage = "Description must be between 1 and 200 characters")]
        public string Description { get; set; } = string.Empty;

        [Required(ErrorMessage = "Amount is required")]
        [Range(0.01, 999999999.99, ErrorMessage = "Amount must be between 0.01 and 999,999,999.99")]
        public decimal Amount { get; set; }

        [Required(ErrorMessage = "Currency is required")]
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public CurrencyCode Currency { get; set; }

        [Required(ErrorMessage = "Transaction type is required")]
        public TransactionType Type { get; set; }

        [Required(ErrorMessage = "Transaction date is required")]
        public DateTimeOffset TransactionDate { get; set; }

        [Required(ErrorMessage = "Category ID is required")]
        [Range(1, int.MaxValue, ErrorMessage = "Category ID must be a positive integer")]
        public int CategoryId { get; set; }

        [Required(ErrorMessage = "Account ID is required")]
        [Range(1, int.MaxValue, ErrorMessage = "Account ID must be a positive integer")]
        public int AccountId { get; set; }

        [StringLength(500, ErrorMessage = "Notes cannot exceed 500 characters")]
        public string? Notes { get; set; }

        // Voice Processing Fields (updatable)
        [StringLength(2000, ErrorMessage = "Original voice text cannot exceed 2000 characters")]
        public string? OriginalVoiceText { get; set; }

        [StringLength(2000, ErrorMessage = "Processed text cannot exceed 2000 characters")]
        public string? ProcessedText { get; set; }

        [StringLength(50, ErrorMessage = "Voice provider cannot exceed 50 characters")]
        public string? VoiceProvider { get; set; }

        public bool IsVoiceGenerated { get; set; } = false;

        // Enhanced Fields (updatable)
        [StringLength(200, ErrorMessage = "Merchant name cannot exceed 200 characters")]
        public string? MerchantName { get; set; }

        [StringLength(200, ErrorMessage = "Location cannot exceed 200 characters")]
        public string? Location { get; set; }

        public List<int> TagIds { get; set; } = new List<int>();

        // Receipt Processing - Keep for future use
        [StringLength(500, ErrorMessage = "Receipt image URL cannot exceed 500 characters")]
        [Url(ErrorMessage = "Receipt image URL must be a valid URL")]
        public string? ReceiptImageUrl { get; set; }

        [StringLength(2000, ErrorMessage = "Receipt OCR text cannot exceed 2000 characters")]
        public string? ReceiptOcrText { get; set; }
        
        // Transfer Fields
        public Guid? TransferPairId { get; set; }

        [Range(0.000001, 999999, ErrorMessage = "Exchange rate must be between 0.000001 and 999,999")]
        public decimal? ExchangeRate { get; set; }

        [Range(0.01, 999999999.99, ErrorMessage = "Original amount must be between 0.01 and 999,999,999.99")]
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

        [Range(1, int.MaxValue, ErrorMessage = "Category ID must be a positive integer")]
        public int? CategoryId { get; set; }

        public TransactionType? Type { get; set; }

        [StringLength(3, MinimumLength = 3, ErrorMessage = "Currency must be a 3-character code")]
        public string? Currency { get; set; }

        [Range(0, 999999999.99, ErrorMessage = "Minimum amount must be between 0 and 999,999,999.99")]
        public decimal? MinAmount { get; set; }

        [Range(0, 999999999.99, ErrorMessage = "Maximum amount must be between 0 and 999,999,999.99")]
        public decimal? MaxAmount { get; set; }

        [StringLength(100, ErrorMessage = "Search term cannot exceed 100 characters")]
        public string? SearchTerm { get; set; }

        public bool? IsVoiceGenerated { get; set; }

        [StringLength(200, ErrorMessage = "Merchant name cannot exceed 200 characters")]
        public string? MerchantName { get; set; }

        [Range(1, 1000, ErrorMessage = "Page number must be between 1 and 1000")]
        public int PageNumber { get; set; } = 1;

        [Range(1, 100, ErrorMessage = "Page size must be between 1 and 100")]
        public int PageSize { get; set; } = 10;

        [StringLength(50, ErrorMessage = "Sort field cannot exceed 50 characters")]
        public string SortBy { get; set; } = "TransactionDate";

        public bool SortDescending { get; set; } = true;
    }
}