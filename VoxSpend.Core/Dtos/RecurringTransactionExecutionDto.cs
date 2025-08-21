using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using VoxSpend.Core.DTOs;
using VoxSpend.Data.Enums;

namespace VoxSpend.Core.Dtos;

/// <summary>
/// DTO for representing a recurring transaction execution
/// </summary>
public class RecurringTransactionExecutionDto
{
    public long Id { get; set; }
    public long RecurringTransactionId { get; set; }
    public long? TransactionId { get; set; }
    
    public DateTimeOffset ScheduledDate { get; set; }
    public DateTimeOffset? ExecutedDate { get; set; }
    
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public ExecutionStatus Status { get; set; }
    
    public decimal? ExecutedAmount { get; set; }
    public string? Notes { get; set; }
    public string? StatusReason { get; set; }
    public Guid? ProcessedByUserId { get; set; }
    
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    
    // Related entity information
    public RecurringTransactionDto? RecurringTransaction { get; set; }
    public TransactionDto? Transaction { get; set; }
}

/// <summary>
/// DTO for approving a recurring transaction execution
/// </summary>
public class ApproveExecutionDto
{
    [Range(0.01, 999999999.99, ErrorMessage = "Amount must be between 0.01 and 999,999,999.99")]
    public decimal? ModifiedAmount { get; set; }
    
    [StringLength(500, ErrorMessage = "Notes cannot exceed 500 characters")]
    public string? Notes { get; set; }
    
    /// <summary>
    /// Whether to execute immediately or just approve for scheduled execution
    /// </summary>
    public bool ExecuteImmediately { get; set; } = false;
}

/// <summary>
/// DTO for rejecting a recurring transaction execution
/// </summary>
public class RejectExecutionDto
{
    [Required(ErrorMessage = "Reason is required")]
    [StringLength(500, MinimumLength = 1, ErrorMessage = "Reason must be between 1 and 500 characters")]
    public string Reason { get; set; } = string.Empty;
    
    /// <summary>
    /// Whether to skip this occurrence or pause the entire recurring transaction
    /// </summary>
    public bool PauseRecurringTransaction { get; set; } = false;
}

/// <summary>
/// DTO for bulk operations on executions
/// </summary>
public class BulkExecutionActionDto
{
    [Required(ErrorMessage = "Execution IDs are required")]
    [MinLength(1, ErrorMessage = "At least one execution ID is required")]
    public List<long> ExecutionIds { get; set; } = new();
    
    [Required(ErrorMessage = "Action is required")]
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public BulkExecutionAction Action { get; set; }
    
    [StringLength(500, ErrorMessage = "Reason cannot exceed 500 characters")]
    public string? Reason { get; set; }
}

/// <summary>
/// Enum for bulk execution actions
/// </summary>
public enum BulkExecutionAction
{
    Approve,
    Reject,
    Cancel,
    Execute
}

/// <summary>
/// DTO for execution summary/statistics
/// </summary>
public class ExecutionSummaryDto
{
    public int TotalExecutions { get; set; }
    public int PendingExecutions { get; set; }
    public int ApprovedExecutions { get; set; }
    public int ExecutedExecutions { get; set; }
    public int CancelledExecutions { get; set; }
    public int FailedExecutions { get; set; }
    
    public decimal TotalExecutedAmount { get; set; }
    public DateTimeOffset? LastExecutionDate { get; set; }
    public DateTimeOffset? NextScheduledDate { get; set; }
}