namespace VoxSpend.Data.Enums;

/// <summary>
/// Defines the recurrence pattern for recurring transactions
/// </summary>
public enum RecurrencePattern
{
    /// <summary>
    /// Custom interval (use RecurrenceInterval property)
    /// </summary>
    Custom = 0,
    
    /// <summary>
    /// Monthly recurrence (every month)
    /// </summary>
    Monthly = 1,
    
    /// <summary>
    /// Quarterly recurrence (every 3 months)
    /// </summary>
    Quarterly = 3,
    
    /// <summary>
    /// Semi-annually recurrence (every 6 months)
    /// </summary>
    SemiAnnually = 6,
    
    /// <summary>
    /// Annual recurrence (every 12 months)
    /// </summary>
    Annually = 12
}