namespace VoxSpend.Data.Enums;

/// <summary>
/// Defines the recurrence pattern for recurring transactions
/// </summary>
public enum RecurrencePattern
{
    /// <summary>
    /// Daily recurrence (every day)
    /// </summary>
    Daily = 1,
    
    /// <summary>
    /// Weekly recurrence (every week)
    /// </summary>
    Weekly = 7,
    
    /// <summary>
    /// Monthly recurrence (every month)
    /// </summary>
    Monthly = 30,
    
    /// <summary>
    /// Quarterly recurrence (every 3 months)
    /// </summary>
    Quarterly = 90,
    
    /// <summary>
    /// Annual recurrence (every year)
    /// </summary>
    Annually = 365
}