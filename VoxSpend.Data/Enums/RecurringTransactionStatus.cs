namespace VoxSpend.Data.Enums;

/// <summary>
/// Defines the status of a recurring transaction
/// </summary>
public enum RecurringTransactionStatus
{
    /// <summary>
    /// The recurring transaction is active and will be processed
    /// </summary>
    Active,
    
    /// <summary>
    /// The recurring transaction is temporarily paused by the user
    /// </summary>
    Paused,
    
    /// <summary>
    /// The recurring transaction has reached its end date or max occurrences
    /// </summary>
    Expired,
    
    /// <summary>
    /// The recurring transaction has been cancelled by the user
    /// </summary>
    Cancelled,
    
    /// <summary>
    /// The recurring transaction has been completed
    /// </summary>
    Completed
}