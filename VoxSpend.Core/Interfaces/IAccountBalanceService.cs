using VoxSpend.Core.Models;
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
    /// Apply a transaction's effect to an account balance (Expense and TransferOut subtract;
    /// Income and TransferIn add), using the amount that is in the account's currency.
    /// The update is atomic, so concurrent requests can't lose each other's changes.
    /// </summary>
    Task ApplyTransactionAsync(int accountId, MoneyAmounts amounts, TransactionType transactionType, Guid userId);

    /// <summary>
    /// Reverse a previously-applied transaction effect on an account balance.
    /// </summary>
    Task ReverseTransactionAsync(int accountId, MoneyAmounts amounts, TransactionType transactionType, Guid userId);
}
