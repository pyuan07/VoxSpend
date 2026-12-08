using VoxSpend.Data.Enums;

namespace VoxSpend.Core.DTOs;

/// <summary>
/// DTO for returning Account data
/// </summary>
public class AccountDto
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public string? Description { get; set; }
    public AccountType Type { get; set; }
    public decimal Balance { get; set; }
    public required string Currency { get; set; }
    public required string Icon { get; set; }
    public required string Color { get; set; }
    public bool IsActive { get; set; }
    public bool IsDefault { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    /// <summary>The account has transactions, so its currency can no longer change (see AccountService.UpdateAccountAsync).</summary>
    public bool CurrencyLocked { get; set; }
}

/// <summary>
/// DTO for creating a new Account
/// </summary>
public class CreateAccountDto
{
    public required string Name { get; set; }
    public string? Description { get; set; }
    public AccountType Type { get; set; }
    public decimal Balance { get; set; } = 0;
    public CurrencyCode Currency { get; set; }
    public string Icon { get; set; } = "wallet";
    public string Color { get; set; } = "#6366f1";
    public bool IsDefault { get; set; } = false;
}

/// <summary>
/// DTO for updating an existing Account
/// </summary>
public class UpdateAccountDto
{
    public required string Name { get; set; }
    public string? Description { get; set; }
    public AccountType Type { get; set; }
    /// <summary>
    /// A corrected balance the user typed in, or null to leave the balance alone. Balances otherwise change
    /// only through transactions and transfers, so an edit form loaded earlier can't overwrite them.
    /// </summary>
    public decimal? Balance { get; set; }
    public CurrencyCode Currency { get; set; }
    public required string Icon { get; set; }
    public required string Color { get; set; }
    public bool IsActive { get; set; }
    public bool IsDefault { get; set; }
}

/// <summary>
/// DTO for Account with transaction statistics
/// </summary>
public class AccountWithStatsDto : AccountDto
{
    public int TransactionCount { get; set; }
    public decimal TotalIncome { get; set; }
    public decimal TotalExpenses { get; set; }
    public DateTimeOffset? LastTransactionDate { get; set; }
}

/// <summary>
/// DTO for updating account balance
/// </summary>
public class UpdateBalanceDto
{
    public decimal Balance { get; set; }
}