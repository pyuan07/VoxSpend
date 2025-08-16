namespace VoxSpend.Data.Enums;

/// <summary>
/// Defines the types of financial accounts available in the system
/// </summary>
public enum AccountType
{
    /// <summary>
    /// Bank checking account
    /// </summary>
    Checking = 0,
    
    /// <summary>
    /// Bank savings account
    /// </summary>
    Savings = 1,
    
    /// <summary>
    /// Credit card account
    /// </summary>
    CreditCard = 2,
    
    /// <summary>
    /// Physical cash account
    /// </summary>
    Cash = 3,
    
    /// <summary>
    /// Investment account (stocks, bonds, etc.)
    /// </summary>
    Investment = 4,
    
    /// <summary>
    /// Loan account (mortgage, personal loan, etc.)
    /// </summary>
    Loan = 5,
    
    /// <summary>
    /// Other account types
    /// </summary>
    Other = 6
}