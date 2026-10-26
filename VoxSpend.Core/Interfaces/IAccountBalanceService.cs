using VoxSpend.Data.Enums;

namespace VoxSpend.Core.Interfaces;

public interface IAccountBalanceService
{
    /// <summary>
    /// Throws a ValidationException unless the account exists and belongs to the user.
    /// Call before persisting anything that references the account.
    /// </summary>
    Task EnsureAccountAccessibleAsync(int accountId, Guid userId);

    /// <summary>
    /// Apply a transaction's effect to an account balance
    /// (Expense and TransferOut subtract; Income and TransferIn add).
    /// </summary>
    Task ApplyTransactionAsync(int accountId, decimal amount, TransactionType transactionType, Guid userId);

    /// <summary>
    /// Reverse a previously-applied transaction effect on an account balance.
    /// </summary>
    Task ReverseTransactionAsync(int accountId, decimal amount, TransactionType transactionType, Guid userId);

    /// <summary>
    /// Resolve the amount to use for balance math: OriginalAmount (account currency) when present,
    /// otherwise the transaction amount.
    /// </summary>
    decimal ResolveBalanceAmount(decimal? originalAmount, decimal transactionAmount);
}
