using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;
using VoxSpend.Data.Enums;

namespace VoxSpend.Data.Entities;

/// <summary>
/// Represents an execution instance of a recurring transaction
/// </summary>
public class RecurringTransactionExecution
{
    [Key]
    public long Id { get; set; }

    [Required]
    public long RecurringTransactionId { get; set; }

    /// <summary>
    /// The actual transaction ID created when this execution is completed (null if not executed yet)
    /// </summary>
    public long? TransactionId { get; set; }

    [Required]
    public DateTimeOffset ScheduledDate { get; set; }

    /// <summary>
    /// The actual date when this execution was processed
    /// </summary>
    public DateTimeOffset? ExecutedDate { get; set; }

    [Required]
    public ExecutionStatus Status { get; set; } = ExecutionStatus.Pending;

    /// <summary>
    /// The actual amount executed (may differ from recurring transaction amount if user modifies)
    /// </summary>
    [Column(TypeName = "decimal(18,2)")]
    public decimal? ExecutedAmount { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }

    /// <summary>
    /// Reason for cancellation or failure
    /// </summary>
    [StringLength(500)]
    public string? StatusReason { get; set; }

    /// <summary>
    /// User who approved/rejected this execution
    /// </summary>
    public Guid? ProcessedByUserId { get; set; }

    // Timestamps
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    // Navigation Properties
    [ForeignKey("RecurringTransactionId")]
    [JsonIgnore]
    public virtual RecurringTransaction RecurringTransaction { get; set; } = null!;

    [ForeignKey("TransactionId")]
    [JsonIgnore]
    public virtual Transaction? Transaction { get; set; }
}