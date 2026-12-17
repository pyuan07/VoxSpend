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

        /// <summary>
        /// Saves an account without its balance, which changes only through <see cref="AdjustBalanceAsync"/>,
        /// <see cref="TryDebitAsync"/> and <see cref="UpdateBalanceAsync"/>: an account loaded before a concurrent
        /// transaction must not write its old balance back.
        /// </summary>
        public override async Task UpdateAsync(Account entity)
        {
            var entry = _dbContext.Entry(entity);
            entry.State = EntityState.Modified;
            entry.Property(a => a.Balance).IsModified = false;
            await _dbContext.SaveChangesAsync();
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
                .AsNoTracking()
                .Where(a => a.Id == accountId && a.UserId == userId)
                .Include(a => a.Transactions)
                .FirstOrDefaultAsync();
        }

        public async Task<AccountStats?> GetAccountStatsAsync(Guid userId, int accountId)
        {
            var account = await _dbSet
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == accountId && a.UserId == userId);

            if (account == null)
                return null;

            var aggregate = await _dbContext.Transactions
                .AsNoTracking()
                .Where(t => t.AccountId == accountId && t.UserId == userId)
                .GroupBy(_ => 1)
                .Select(g => new
                {
                    Count = g.Count(),
                    TotalIncome = g.Sum(t => t.Type == TransactionType.Income ? t.Amount : 0m),
                    TotalExpenses = g.Sum(t => t.Type == TransactionType.Expense ? t.Amount : 0m),
                    LastTransactionDate = g.Max(t => (DateTimeOffset?)t.TransactionDate)
                })
                .FirstOrDefaultAsync();

            return aggregate == null
                ? new AccountStats(account, 0, 0m, 0m, null)
                : new AccountStats(
                    account,
                    aggregate.Count,
                    aggregate.TotalIncome,
                    aggregate.TotalExpenses,
                    aggregate.LastTransactionDate);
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

        public async Task AdjustBalanceAsync(int accountId, decimal delta)
        {
            if (!_dbContext.Database.IsRelational())
            {
                await ApplyInMemoryAsync(accountId, delta, requireFunds: false);
                return;
            }

            var now = DateTimeOffset.UtcNow;
            await _dbSet.Where(a => a.Id == accountId)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(a => a.Balance, a => a.Balance + delta)
                    .SetProperty(a => a.UpdatedAt, now));
            await RefreshTrackedBalanceAsync(accountId);
        }

        public async Task<bool> TryDebitAsync(int accountId, decimal amount)
        {
            if (!_dbContext.Database.IsRelational())
                return await ApplyInMemoryAsync(accountId, -amount, requireFunds: true);

            var now = DateTimeOffset.UtcNow;
            var updated = await _dbSet.Where(a => a.Id == accountId && a.Balance >= amount)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(a => a.Balance, a => a.Balance - amount)
                    .SetProperty(a => a.UpdatedAt, now));
            await RefreshTrackedBalanceAsync(accountId);
            return updated == 1;
        }

        /// <summary>
        /// ExecuteUpdate bypasses the change tracker. If this request already loaded the account, bring its
        /// Balance up to date and mark it unchanged, so a later SaveChanges doesn't write the stale value back.
        /// </summary>
        private async Task RefreshTrackedBalanceAsync(int accountId)
        {
            var tracked = _dbSet.Local.FirstOrDefault(a => a.Id == accountId);
            if (tracked == null)
                return;

            var current = await _dbSet.AsNoTracking()
                .Where(a => a.Id == accountId)
                .Select(a => new { a.Balance, a.UpdatedAt })
                .FirstAsync();

            var entry = _dbContext.Entry(tracked);
            entry.Property(a => a.Balance).CurrentValue = current.Balance;
            entry.Property(a => a.Balance).OriginalValue = current.Balance;
            entry.Property(a => a.UpdatedAt).CurrentValue = current.UpdatedAt;
            entry.Property(a => a.UpdatedAt).OriginalValue = current.UpdatedAt;
        }

        /// <summary>Non-relational providers (unit tests) have no ExecuteUpdate; apply through the tracker.</summary>
        private async Task<bool> ApplyInMemoryAsync(int accountId, decimal delta, bool requireFunds)
        {
            var account = await _dbSet.FindAsync(accountId);
            if (account == null || (requireFunds && account.Balance + delta < 0))
                return false;

            account.Balance += delta;
            await _dbContext.SaveChangesAsync();
            return true;
        }
    }
}