using Microsoft.EntityFrameworkCore;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;
using VoxSpend.Data.Interfaces.Repositories;

namespace VoxSpend.Data.Repositories.Implementations
{
    /// <summary>
    /// Repository implementation for Account operations
    /// </summary>
    public class AccountRepository : Repository<Account>, IAccountRepository
    {
        public AccountRepository(AppDbContext dbContext) : base(dbContext)
        {
        }

        public async Task<IReadOnlyList<Account>> GetActiveAccountsAsync(Guid userId)
        {
            return await _dbSet
                .Where(a => a.UserId == userId && a.IsActive)
                .OrderBy(a => a.Name)
                .ToListAsync();
        }

        public async Task<IReadOnlyList<Account>> GetAccountsByTypeAsync(Guid userId, AccountType accountType)
        {
            return await _dbSet
                .Where(a => a.UserId == userId && a.Type == accountType && a.IsActive)
                .OrderBy(a => a.Name)
                .ToListAsync();
        }

        public async Task<Account?> GetDefaultAccountAsync(Guid userId)
        {
            return await _dbSet
                .FirstOrDefaultAsync(a => a.UserId == userId && a.IsDefault && a.IsActive);
        }

        public async Task SetDefaultAccountAsync(Guid userId, int accountId)
        {
            // First, unset all existing default accounts for this user
            var currentDefaults = await _dbSet
                .Where(a => a.UserId == userId && a.IsDefault)
                .ToListAsync();

            foreach (var account in currentDefaults)
            {
                account.IsDefault = false;
            }

            // Set the new default account
            var newDefaultAccount = await _dbSet
                .FirstOrDefaultAsync(a => a.Id == accountId && a.UserId == userId);

            if (newDefaultAccount != null)
            {
                newDefaultAccount.IsDefault = true;
            }

            await _dbContext.SaveChangesAsync();
        }

        public async Task<Account?> GetAccountWithStatsAsync(Guid userId, int accountId)
        {
            return await _dbSet
                .Where(a => a.Id == accountId && a.UserId == userId)
                .Include(a => a.Transactions)
                .FirstOrDefaultAsync();
        }

        public async Task UpdateBalanceAsync(int accountId, decimal newBalance)
        {
            var account = await _dbSet.FindAsync(accountId);
            if (account != null)
            {
                account.Balance = newBalance;
                await _dbContext.SaveChangesAsync();
            }
        }
    }
}