using VoxSpend.Core.DTOs;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;

namespace VoxSpend.Core.Mapping;

public static class AccountMappings
{
    public static AccountDto ToDto(this Account account) => Fill(new AccountDto
    {
        Name = account.Name,
        Currency = account.Currency.ToString(),
        Icon = account.Icon,
        Color = account.Color
    }, account);

    /// <summary>Includes transaction statistics; <see cref="Account.Transactions"/> must be loaded.</summary>
    public static AccountWithStatsDto ToDtoWithStats(this Account account)
    {
        var transactions = account.Transactions;
        return account.ToDtoWithStats(
            transactions.Count,
            transactions.Where(t => t.Type == TransactionType.Income).Sum(t => t.Amount),
            transactions.Where(t => t.Type == TransactionType.Expense).Sum(t => t.Amount),
            transactions.Count > 0 ? transactions.Max(t => t.TransactionDate) : null);
    }

    /// <summary>Includes pre-aggregated transaction statistics without loading transaction entities.</summary>
    public static AccountWithStatsDto ToDtoWithStats(
        this Account account,
        int transactionCount,
        decimal totalIncome,
        decimal totalExpenses,
        DateTimeOffset? lastTransactionDate)
    {
        var dto = Fill(new AccountWithStatsDto
        {
            Name = account.Name,
            Currency = account.Currency.ToString(),
            Icon = account.Icon,
            Color = account.Color
        }, account);

        dto.TransactionCount = transactionCount;
        dto.TotalIncome = totalIncome;
        dto.TotalExpenses = totalExpenses;
        dto.LastTransactionDate = lastTransactionDate;
        return dto;
    }

    /// <summary>Owner (UserId) is set by the caller.</summary>
    public static Account ToEntity(this CreateAccountDto dto) => new()
    {
        Name = dto.Name,
        Description = dto.Description,
        Type = dto.Type,
        Balance = dto.Balance,
        Currency = dto.Currency,
        Icon = dto.Icon,
        Color = dto.Color,
        IsDefault = dto.IsDefault
    };

    /// <summary>
    /// Copies the editable fields. Balance is included on purpose: the account form lets users
    /// correct an opening balance manually.
    /// </summary>
    public static void ApplyTo(this UpdateAccountDto dto, Account account)
    {
        account.Name = dto.Name;
        account.Description = dto.Description;
        account.Type = dto.Type;
        account.Currency = dto.Currency;
        account.Icon = dto.Icon;
        account.Color = dto.Color;
        account.IsActive = dto.IsActive;
        account.IsDefault = dto.IsDefault;
    }

    private static T Fill<T>(T dto, Account account) where T : AccountDto
    {
        dto.Id = account.Id;
        dto.Description = account.Description;
        dto.Type = account.Type;
        dto.Balance = account.Balance;
        dto.IsActive = account.IsActive;
        dto.IsDefault = account.IsDefault;
        dto.CreatedAt = account.CreatedAt;
        dto.UpdatedAt = account.UpdatedAt;
        return dto;
    }
}
