using Microsoft.EntityFrameworkCore;
using VoxSpend.Core.DTOs;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Mapping;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;
using VoxSpend.Data.Interfaces.Repositories;
using VoxSpend.Core.Exceptions;

namespace VoxSpend.Core.Services
{
    /// <summary>
    /// Service for Account operations
    /// </summary>
    public class AccountService : BaseService<Account, AccountDto, CreateAccountDto, UpdateAccountDto>, IAccountService
    {
        private readonly IAccountRepository _accountRepository;
        private readonly ITransactionRepository _transactionRepository;
        private readonly ITransferService _transferService;

        public AccountService(IAccountRepository accountRepository, ITransactionRepository transactionRepository, ITransferService transferService)
            : base(accountRepository)
        {
            _accountRepository = accountRepository ?? throw new ArgumentNullException(nameof(accountRepository));
            _transactionRepository = transactionRepository ?? throw new ArgumentNullException(nameof(transactionRepository));
            _transferService = transferService ?? throw new ArgumentNullException(nameof(transferService));
        }

        protected override Account ToEntity(CreateAccountDto createDto) => createDto.ToEntity();

        protected override void ApplyUpdate(UpdateAccountDto updateDto, Account entity) => updateDto.ApplyTo(entity);

        protected override bool ValidateUserAccess(Account? entity, Guid userId)
        {
            return entity?.UserId == userId;
        }

        protected override void SetUserId(Account entity, Guid userId)
        {
            entity.UserId = userId;
        }

        public async Task<Account?> GetAccountByIdAsync(int accountId, Guid userId)
        {
            return await GetEntityByIdAsync(accountId, userId);
        }

        public async Task<IEnumerable<AccountDto>> GetUserAccountsAsync(Guid userId)
        {
            var accounts = await _accountRepository.GetActiveAccountsAsync(userId);
            var ids = accounts.Select(a => a.Id).ToList();
            var used = (await _transactionRepository.GetQueryable()
                    .Where(t => ids.Contains(t.AccountId))
                    .Select(t => t.AccountId)
                    .Distinct()
                    .ToListAsync())
                .ToHashSet();
            return accounts.Select(a =>
            {
                var dto = a.ToDto();
                dto.CurrencyLocked = used.Contains(a.Id);
                return dto;
            }).ToList();
        }

        public async Task<IEnumerable<AccountDto>> GetAccountsByTypeAsync(Guid userId, AccountType accountType)
        {
            var accounts = await _accountRepository.GetAccountsByTypeAsync(userId, accountType);
            return accounts.Select(a => a.ToDto()).ToList();
        }

        public async Task<AccountDto?> GetDefaultAccountAsync(Guid userId)
        {
            var account = await _accountRepository.GetDefaultAccountAsync(userId);
            return account?.ToDto();
        }

        public async Task<Account> CreateAccountAsync(CreateAccountDto createAccountDto, Guid userId)
        {
            // If this is marked as default, ensure no other accounts are default
            if (createAccountDto.IsDefault)
            {
                await ClearExistingDefaultAccount(userId);
            }

            return await CreateEntityAsync(createAccountDto, userId);
        }

        public async Task<Account> UpdateAccountAsync(int accountId, UpdateAccountDto updateAccountDto, Guid userId)
        {
            // An account's balance and history are in its currency: once used, the currency is fixed.
            // (To switch, create an account in the new currency and transfer the balance.)
            var existing = await _accountRepository.GetByIdAsync(accountId);
            if (existing != null && existing.UserId == userId && existing.Currency != updateAccountDto.Currency
                && await _transactionRepository.AnyAsync(t => t.AccountId == accountId))
            {
                throw new ValidationException(
                    $"This account already has transactions in {existing.Currency}, so its currency can't change. Create a new account in {updateAccountDto.Currency} and transfer the balance.");
            }

            return await _accountRepository.ExecuteInTransactionAsync(async () =>
            {
                // If this is being set as default, ensure no other accounts are default
                if (updateAccountDto.IsDefault)
                {
                    await ClearExistingDefaultAccount(userId, accountId);
                }

                var account = await UpdateEntityAsync(accountId, updateAccountDto, userId);

                // Only a balance the user corrected is written; the form sends none otherwise.
                if (updateAccountDto.Balance is { } correctedBalance && correctedBalance != account.Balance)
                {
                    await _accountRepository.UpdateBalanceAsync(accountId, correctedBalance);
                    account.Balance = correctedBalance;
                }

                return account;
            });
        }

        /// <summary>
        /// Clear existing default account for user (optionally excluding specific account)
        /// </summary>
        private async Task ClearExistingDefaultAccount(Guid userId, int? excludeAccountId = null)
        {
            var currentDefault = await _accountRepository.GetDefaultAccountAsync(userId);
            if (currentDefault != null && currentDefault.Id != excludeAccountId)
            {
                currentDefault.IsDefault = false;
                await _accountRepository.UpdateAsync(currentDefault);
            }
        }

        public async Task SetDefaultAccountAsync(int accountId, Guid userId)
        {
            await _accountRepository.SetDefaultAccountAsync(userId, accountId);
        }

        public async Task DeactivateAccountAsync(int accountId, Guid userId)
        {
            var account = await GetAccountByIdAsync(accountId, userId);
            if (account == null)
            {
                throw new EntityNotFoundException(typeof(Account), accountId);
            }

            account.IsActive = false;
            account.IsDefault = false; // Can't be default if inactive

            await _accountRepository.UpdateAsync(account);
        }

        public async Task UpdateAccountBalanceAsync(int accountId, decimal newBalance, Guid userId)
        {
            var account = await GetAccountByIdAsync(accountId, userId);
            if (account == null)
            {
                throw new EntityNotFoundException(typeof(Account), accountId);
            }

            await _accountRepository.UpdateBalanceAsync(accountId, newBalance);
        }

        public async Task<AccountWithStatsDto?> GetAccountWithStatsAsync(int accountId, Guid userId)
        {
            var stats = await _accountRepository.GetAccountStatsAsync(userId, accountId);
            return stats == null
                ? null
                : stats.Account.ToDtoWithStats(
                    stats.TransactionCount,
                    stats.TotalIncome,
                    stats.TotalExpenses,
                    stats.LastTransactionDate);
        }

        public async Task<bool> DeleteAccountAsync(int accountId, int transferToAccountId, Guid userId)
        {
            // Validate the account being deleted exists and belongs to user
            var accountToDelete = await GetAccountByIdAsync(accountId, userId);
            if (accountToDelete == null)
            {
                throw new EntityNotFoundException(typeof(Account), accountId);
            }

            // Validate the transfer target account exists and belongs to user
            var transferToAccount = await GetAccountByIdAsync(transferToAccountId, userId);
            if (transferToAccount == null)
            {
                throw new ValidationException($"Target account with ID {transferToAccountId} does not exist or does not belong to the user");
            }

            // Cannot delete and transfer to the same account
            if (accountId == transferToAccountId)
            {
                throw new ValidationException("Cannot transfer transactions to the same account that is being deleted");
            }

            // Use the new transfer service for proper account deletion
            var transferResult = await _transferService.DeleteAccountWithTransferAsync(accountId, transferToAccountId, userId);
            
            if (!transferResult.Success)
            {
                throw new InvalidOperationException($"Failed to delete account: {transferResult.Message}");
            }

            return true;
        }
    }
}