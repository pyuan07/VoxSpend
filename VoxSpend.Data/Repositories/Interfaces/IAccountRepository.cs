using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;

namespace VoxSpend.Data.Interfaces.Repositories
{
    /// <summary>Account paired with SQL-aggregated transaction totals.</summary>
    public sealed record AccountStats(
        Account Account,
        int TransactionCount,
        decimal TotalIncome,
        decimal TotalExpenses,
        DateTimeOffset? LastTransactionDate);

    /// <summary>
    /// Repository interface for Account operations
    /// </summary>
    public interface IAccountRepository : IRepository<Account>
    {
        /// <summary>
        /// Get active accounts for a specific user
        /// </summary>
        Task<IReadOnlyList<Account>> GetActiveAccountsAsync(Guid userId);
        
        /// <summary>
        /// Get accounts by type for a specific user
        /// </summary>
        Task<IReadOnlyList<Account>> GetAccountsByTypeAsync(Guid userId, AccountType accountType);
        
        /// <summary>
        /// Get the default account for a specific user
        /// </summary>
        Task<Account?> GetDefaultAccountAsync(Guid userId);
        
        /// <summary>
        /// Set an account as the default account (and unset others)
        /// </summary>
        Task SetDefaultAccountAsync(Guid userId, int accountId);
        
        /// <summary>
        /// Get account with its transaction count
        /// </summary>
        Task<Account?> GetAccountWithStatsAsync(Guid userId, int accountId);

        /// <summary>
        /// Get account with database-aggregated transaction statistics without loading transaction rows.
        /// </summary>
        Task<AccountStats?> GetAccountStatsAsync(Guid userId, int accountId);
        
        /// <summary>
        /// Update account balance
        /// </summary>
        Task UpdateBalanceAsync(int accountId, decimal newBalance);

        /// <summary>
        /// Atomically adds <paramref name="delta"/> to the balance (one UPDATE ... SET Balance = Balance + delta),
        /// so concurrent requests cannot overwrite each other's changes.
        /// </summary>
        Task AdjustBalanceAsync(int accountId, decimal delta);

        /// <summary>
        /// Atomically subtracts <paramref name="amount"/> only if the balance covers it.
        /// Returns false, changing nothing, when funds are insufficient.
        /// </summary>
        Task<bool> TryDebitAsync(int accountId, decimal amount);
    }
}