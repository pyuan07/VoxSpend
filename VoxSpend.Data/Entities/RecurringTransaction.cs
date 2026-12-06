using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;
using VoxSpend.Data.Enums;

namespace VoxSpend.Data.Entities;

/// <summary>
/// Represents a recurring transaction template for automatic transaction creation
/// </summary>
/// <summary>
/// Represents a recurring transaction template for automatic transaction creation
/// </summary>
public class RecurringTransaction
{
    [Key]
    public long Id { get; set; }

    [Required]
    public Guid UserId { get; set; }

    [Required]
    [StringLength(200)]
    public required string Name { get; set; }

    [Required]
    [StringLength(500)]
    public required string Description { get; set; }

    [Required]
    [Column(TypeName = "decimal(18,2)")]
    public decimal Amount { get; set; }

    [Required]
    [StringLength(3)]
    public CurrencyCode Currency { get; set; }

    [Required]
    public TransactionType Type { get; set; } = TransactionType.Expense;

    [Required]
    public int CategoryId { get; set; }

    [Required]
    public int AccountId { get; set; }

    // Recurrence Configuration
    [Required]
    public RecurrencePattern Pattern { get; set; }

    /// <summary>
    /// Interval for custom recurrence patterns (e.g., every 2 months = 2)
    /// </summary>
    public int RecurrenceInterval { get; set; } = 1;

    [Required]
    public DateTimeOffset StartDate { get; set; }

    /// <summary>
    /// End date for the recurring transaction. Null means infinite (no end date)
    /// </summary>
    public DateTimeOffset? EndDate { get; set; }

    /// <summary>
    /// IANA time zone the schedule runs in (e.g. "Asia/Kuala_Lumpur"). Occurrences fall
    /// on local calendar days in this zone, so "the 31st" means the user's 31st.
    /// </summary>
    [Required]
    [StringLength(64)]
    public string TimeZoneId { get; set; } = "UTC";

    // Execution Configuration
    [Required]
    public bool RequiresApproval { get; set; } = true;

    /// <summary>
    /// Number of days before execution date to create pending approval
    /// </summary>
    public int DaysBeforeNotification { get; set; } = 3;

    // Status and Tracking
    [Required]
    public RecurringTransactionStatus Status { get; set; } = RecurringTransactionStatus.Active;

    /// <summary>
    /// Last date this recurring transaction was executed
    /// </summary>
    public DateTimeOffset? LastExecutedDate { get; set; }

    /// <summary>
    /// Next scheduled execution date
    /// </summary>
    public DateTimeOffset? NextExecutionDate { get; set; }

    /// <summary>
    /// Total number of times this recurring transaction has been executed
    /// </summary>
    public int ExecutionCount { get; set; } = 0;

    [StringLength(1000)]
    public string? Notes { get; set; }

    // Timestamps
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    // Navigation Properties
    [ForeignKey("CategoryId")]
    [JsonIgnore]
    public virtual Category Category { get; set; } = null!;

    [ForeignKey("AccountId")]
    [JsonIgnore]
    public virtual Account Account { get; set; } = null!;

    /// <summary>
    /// Collection of execution records for this recurring transaction
    /// </summary>
    [JsonIgnore]
    public virtual ICollection<RecurringTransactionExecution> Executions { get; set; } = new List<RecurringTransactionExecution>();
}