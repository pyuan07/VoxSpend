using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using VoxSpend.Data.Enums;

namespace VoxSpend.Core.DTOs;

/// <summary>
/// DTO for representing a recurring transaction
/// </summary>
public class RecurringTransactionDto
{
    public long Id { get; set; }
    public Guid UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public CurrencyCode Currency { get; set; }
    
    // Changed: Remove JsonConverter to return as integer like regular transactions
    public TransactionType Type { get; set; }
    
    public int CategoryId { get; set; }
    public string? CategoryName { get; set; }
    
    // Added: Category details to match regular transactions
    public string CategoryIcon { get; set; } = string.Empty;
    public string CategoryColor { get; set; } = string.Empty;
    public string CategorySymbol { get; set; } = string.Empty;
    
    public int AccountId { get; set; }
    public string? AccountName { get; set; }
    
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public RecurrencePattern Pattern { get; set; }
    
    public int RecurrenceInterval { get; set; }
    public DateTimeOffset StartDate { get; set; }

    /// <summary>
    /// IANA time zone the schedule runs in
    /// </summary>
    public string TimeZoneId { get; set; } = "UTC";
    
    /// <summary>
    /// End date for the recurring transaction. Null means infinite (no end date)
    /// </summary>
    public DateTimeOffset? EndDate { get; set; }
    
    public bool RequiresApproval { get; set; }
    public int DaysBeforeNotification { get; set; }
    
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public RecurringTransactionStatus Status { get; set; }
    
    public DateTimeOffset? LastExecutedDate { get; set; }
    public DateTimeOffset? NextExecutionDate { get; set; }
    public int ExecutionCount { get; set; }
    
    public string? Notes { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

/// <summary>
/// DTO for creating a new recurring transaction
/// </summary>
public class CreateRecurringTransactionDto
{
    [Required(ErrorMessage = "Name is required")]
    [StringLength(200, MinimumLength = 1, ErrorMessage = "Name must be between 1 and 200 characters")]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Optional longer description; defaults to <see cref="Name"/>
    /// </summary>
    [StringLength(500, ErrorMessage = "Description cannot exceed 500 characters")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Amount is required")]
    [Range(0.01, 999999999.99, ErrorMessage = "Amount must be between 0.01 and 999,999,999.99")]
    public decimal Amount { get; set; }

    [Required(ErrorMessage = "Currency is required")]
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public CurrencyCode Currency { get; set; }

    [Required(ErrorMessage = "Transaction type is required")]
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public TransactionType Type { get; set; } = TransactionType.Expense;

    [Required(ErrorMessage = "Category ID is required")]
    [Range(1, int.MaxValue, ErrorMessage = "Category ID must be a positive integer")]
    public int CategoryId { get; set; }

    [Required(ErrorMessage = "Account ID is required")]
    [Range(1, int.MaxValue, ErrorMessage = "Account ID must be a positive integer")]
    public int AccountId { get; set; }

    [Required(ErrorMessage = "Recurrence pattern is required")]
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public RecurrencePattern Pattern { get; set; }

    [Range(1, 365, ErrorMessage = "Recurrence interval must be between 1 and 365")]
    public int RecurrenceInterval { get; set; } = 1;

    [Required(ErrorMessage = "Start date is required")]
    public DateTimeOffset StartDate { get; set; }

    /// <summary>
    /// End date for the recurring transaction. Null means infinite (no end date)
    /// </summary>
    public DateTimeOffset? EndDate { get; set; }

    /// <summary>
    /// Whether this recurring transaction is enabled. Maps to Status (Active/Paused)
    /// </summary>
    public bool IsEnabled { get; set; } = true;

    /// <summary>
    /// IANA time zone of the user (e.g. "Asia/Kuala_Lumpur"); occurrences fall on local days in this zone.
    /// Defaults to UTC on create and to the stored zone on update.
    /// </summary>
    [StringLength(64, ErrorMessage = "Time zone cannot exceed 64 characters")]
    public string? TimeZoneId { get; set; }

    public bool RequiresApproval { get; set; } = false;

    [Range(0, 30, ErrorMessage = "Days before notification must be between 0 and 30")]
    public int DaysBeforeNotification { get; set; } = 1;

    [StringLength(1000, ErrorMessage = "Notes cannot exceed 1000 characters")]
    public string? Notes { get; set; }
}

/// <summary>
/// DTO for updating an existing recurring transaction
/// </summary>
public class UpdateRecurringTransactionDto
{
    [Required(ErrorMessage = "Name is required")]
    [StringLength(200, MinimumLength = 1, ErrorMessage = "Name must be between 1 and 200 characters")]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Optional longer description; defaults to <see cref="Name"/>
    /// </summary>
    [StringLength(500, ErrorMessage = "Description cannot exceed 500 characters")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Amount is required")]
    [Range(0.01, 999999999.99, ErrorMessage = "Amount must be between 0.01 and 999,999,999.99")]
    public decimal Amount { get; set; }

    [Required(ErrorMessage = "Currency is required")]
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public CurrencyCode Currency { get; set; }

    [Required(ErrorMessage = "Transaction type is required")]
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public TransactionType Type { get; set; }

    [Required(ErrorMessage = "Category ID is required")]
    [Range(1, int.MaxValue, ErrorMessage = "Category ID must be a positive integer")]
    public int CategoryId { get; set; }

    [Required(ErrorMessage = "Account ID is required")]
    [Range(1, int.MaxValue, ErrorMessage = "Account ID must be a positive integer")]
    public int AccountId { get; set; }

    [Required(ErrorMessage = "Recurrence pattern is required")]
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public RecurrencePattern Pattern { get; set; }

    [Range(1, 365, ErrorMessage = "Recurrence interval must be between 1 and 365")]
    public int RecurrenceInterval { get; set; }

    /// <summary>
    /// End date for the recurring transaction. Null means infinite (no end date)
    /// </summary>
    public DateTimeOffset? EndDate { get; set; }

    /// <summary>
    /// IANA time zone of the user (e.g. "Asia/Kuala_Lumpur"); occurrences fall on local days in this zone.
    /// Defaults to UTC on create and to the stored zone on update.
    /// </summary>
    [StringLength(64, ErrorMessage = "Time zone cannot exceed 64 characters")]
    public string? TimeZoneId { get; set; }

    public bool RequiresApproval { get; set; }

    [Range(0, 30, ErrorMessage = "Days before notification must be between 0 and 30")]
    public int DaysBeforeNotification { get; set; }

    [StringLength(1000, ErrorMessage = "Notes cannot exceed 1000 characters")]
    public string? Notes { get; set; }
}

/// <summary>
/// DTO for filtering recurring transactions
/// </summary>
public class RecurringTransactionFilterDto
{
    public RecurringTransactionStatus? Status { get; set; }
    public TransactionType? Type { get; set; }
    public int? CategoryId { get; set; }
    public int? AccountId { get; set; }
    public RecurrencePattern? Pattern { get; set; }
    public DateTimeOffset? StartDate { get; set; }
    public DateTimeOffset? EndDate { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 50;
    public string? SearchTerm { get; set; }
}