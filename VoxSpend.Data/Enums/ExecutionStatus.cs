namespace VoxSpend.Data.Enums;

/// <summary>
/// Defines the status of a recurring transaction execution
/// </summary>
public enum ExecutionStatus
{
    /// <summary>
    /// The execution is scheduled and waiting for approval or processing
    /// </summary>
    Pending,
    
    /// <summary>
    /// The execution has been approved by the user (for manual approval workflows)
    /// </summary>
    Approved,
    
    /// <summary>
    /// The execution has been completed and the transaction created
    /// </summary>
    Executed,
    
    /// <summary>
    /// The execution was cancelled by the user
    /// </summary>
    Cancelled,
    
    /// <summary>
    /// The execution failed due to an error
    /// </summary>
    Failed
}