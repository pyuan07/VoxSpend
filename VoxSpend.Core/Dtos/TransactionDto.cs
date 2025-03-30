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
        public string? Notes { get; set; }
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
        public DateTimeOffset TransactionDate { get; set; } = DateTimeOffset.Now;
        public int CategoryId { get; set; }
        public string? Notes { get; set; }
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
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public string SortBy { get; set; } = "TransactionDate";
        public bool SortDescending { get; set; } = true;
    }
}
