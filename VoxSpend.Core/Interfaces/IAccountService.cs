using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using VoxSpend.Core.DTOs;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;

namespace VoxSpend.Core.Interfaces
{
    /// <summary>
    /// Service interface for Account operations
    /// </summary>
    public interface IAccountService
    {
        /// <summary>
        /// Get account by ID for a specific user
        /// </summary>
        Task<Account?> GetAccountByIdAsync(int accountId, Guid userId);

        /// <summary>
        /// Get all active accounts for a user
        /// </summary>
        Task<IEnumerable<AccountDto>> GetUserAccountsAsync(Guid userId);

        /// <summary>
        /// Get accounts by type for a user
        /// </summary>
        Task<IEnumerable<AccountDto>> GetAccountsByTypeAsync(Guid userId, AccountType accountType);

        /// <summary>
        /// Get the default account for a user
        /// </summary>
        Task<AccountDto?> GetDefaultAccountAsync(Guid userId);

        /// <summary>
        /// Create a new account
        /// </summary>
        Task<Account> CreateAccountAsync(CreateAccountDto createAccountDto, Guid userId);

        /// <summary>
        /// Update an existing account
        /// </summary>
        Task<Account> UpdateAccountAsync(int accountId, UpdateAccountDto updateAccountDto, Guid userId);

        /// <summary>
        /// Set an account as default
        /// </summary>
        Task SetDefaultAccountAsync(int accountId, Guid userId);

        /// <summary>
        /// Deactivate an account (soft delete)
        /// </summary>
        Task DeactivateAccountAsync(int accountId, Guid userId);

        /// <summary>
        /// Update account balance
        /// </summary>
        Task UpdateAccountBalanceAsync(int accountId, decimal newBalance, Guid userId);

        /// <summary>
        /// Get account with transaction statistics
        /// </summary>
        Task<AccountWithStatsDto?> GetAccountWithStatsAsync(int accountId, Guid userId);

        /// <summary>
        /// Delete an account and transfer all its transactions to another account
        /// </summary>
        Task<bool> DeleteAccountAsync(int accountId, int transferToAccountId, Guid userId);
    }
}