using Microsoft.EntityFrameworkCore;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Interfaces.Repositories;

namespace VoxSpend.Data.Repositories.Implementations
{
    /// <summary>
    /// Repository for category operations
    /// </summary>
    public class CategoryRepository : Repository<Category>, ICategoryRepository
    {
        public CategoryRepository(AppDbContext dbContext) : base(dbContext)
        {
        }

        public async Task<bool> IsInUseAsync(int categoryId) =>
            await _dbContext.Transactions.AnyAsync(t => t.CategoryId == categoryId)
            || await _dbContext.RecurringTransactions.AnyAsync(r => r.CategoryId == categoryId);

        public async Task<IReadOnlyDictionary<int, CategoryUsage>> GetUsageAsync(Guid userId)
        {
            var transactions = await _dbContext.Transactions
                .Where(t => t.UserId == userId)
                .GroupBy(t => t.CategoryId)
                .Select(g => new { CategoryId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.CategoryId, x => x.Count);

            var recurring = await _dbContext.RecurringTransactions
                .Where(r => r.UserId == userId)
                .GroupBy(r => r.CategoryId)
                .Select(g => new { CategoryId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.CategoryId, x => x.Count);

            return transactions.Keys.Union(recurring.Keys).ToDictionary(
                id => id,
                id => new CategoryUsage(transactions.GetValueOrDefault(id), recurring.GetValueOrDefault(id)));
        }

        public async Task ReassignAsync(int fromCategoryId, int toCategoryId, Guid userId)
        {
            if (!_dbContext.Database.IsRelational())
            {
                await ReassignTrackedAsync(fromCategoryId, toCategoryId, userId);
                return;
            }

            var now = DateTimeOffset.UtcNow;
            await _dbContext.Transactions
                .Where(t => t.UserId == userId && t.CategoryId == fromCategoryId)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(t => t.CategoryId, toCategoryId)
                    .SetProperty(t => t.UpdatedAt, now));
            await _dbContext.RecurringTransactions
                .Where(r => r.UserId == userId && r.CategoryId == fromCategoryId)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(r => r.CategoryId, toCategoryId)
                    .SetProperty(r => r.UpdatedAt, now));
            await _dbContext.Budgets
                .Where(b => b.UserId == userId && b.CategoryId == fromCategoryId)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(b => b.CategoryId, (int?)toCategoryId)
                    .SetProperty(b => b.UpdatedAt, now));
        }

        /// <summary>Non-relational providers (unit tests) have no ExecuteUpdate; apply through the tracker.</summary>
        private async Task ReassignTrackedAsync(int fromCategoryId, int toCategoryId, Guid userId)
        {
            foreach (var t in await _dbContext.Transactions.Where(t => t.UserId == userId && t.CategoryId == fromCategoryId).ToListAsync())
                t.CategoryId = toCategoryId;
            foreach (var r in await _dbContext.RecurringTransactions.Where(r => r.UserId == userId && r.CategoryId == fromCategoryId).ToListAsync())
                r.CategoryId = toCategoryId;
            foreach (var b in await _dbContext.Budgets.Where(b => b.UserId == userId && b.CategoryId == fromCategoryId).ToListAsync())
                b.CategoryId = toCategoryId;
            await _dbContext.SaveChangesAsync();
        }
    }
}
