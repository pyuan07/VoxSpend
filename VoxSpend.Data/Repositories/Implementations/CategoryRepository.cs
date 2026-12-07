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
            || await _dbContext.RecurringTransactions.AnyAsync(r => r.CategoryId == categoryId)
            || await _dbContext.Budgets.AnyAsync(b => b.CategoryId == categoryId);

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

            var budgets = await _dbContext.Budgets
                .Where(b => b.UserId == userId && b.CategoryId != null)
                .GroupBy(b => b.CategoryId!.Value)
                .Select(g => new { CategoryId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.CategoryId, x => x.Count);

            return transactions.Keys.Union(recurring.Keys).Union(budgets.Keys).ToDictionary(
                id => id,
                id => new CategoryUsage(
                    transactions.GetValueOrDefault(id),
                    recurring.GetValueOrDefault(id),
                    budgets.GetValueOrDefault(id)));
        }

        public async Task ReassignAsync(int fromCategoryId, int toCategoryId, Guid userId)
        {
            var now = DateTimeOffset.UtcNow;

            await ReassignSetAsync(
                _dbContext.Transactions.Where(t => t.UserId == userId && t.CategoryId == fromCategoryId),
                s => s.SetProperty(t => t.CategoryId, toCategoryId).SetProperty(t => t.UpdatedAt, now),
                t => { t.CategoryId = toCategoryId; t.UpdatedAt = now; });

            await ReassignSetAsync(
                _dbContext.RecurringTransactions.Where(r => r.UserId == userId && r.CategoryId == fromCategoryId),
                s => s.SetProperty(r => r.CategoryId, toCategoryId).SetProperty(r => r.UpdatedAt, now),
                r => { r.CategoryId = toCategoryId; r.UpdatedAt = now; });

            await ReassignSetAsync(
                _dbContext.Budgets.Where(b => b.UserId == userId && b.CategoryId == fromCategoryId),
                s => s.SetProperty(b => b.CategoryId, (int?)toCategoryId).SetProperty(b => b.UpdatedAt, now),
                b => { b.CategoryId = toCategoryId; b.UpdatedAt = now; });

            if (!_dbContext.Database.IsRelational())
                await _dbContext.SaveChangesAsync();
        }

        /// <summary>Uses ExecuteUpdate on relational providers and falls back to tracked updates in unit tests.</summary>
        private async Task ReassignSetAsync<TEntity>(
            IQueryable<TEntity> query,
            Action<Microsoft.EntityFrameworkCore.Query.UpdateSettersBuilder<TEntity>> setColumns,
            Action<TEntity> applyTracked) where TEntity : class
        {
            if (_dbContext.Database.IsRelational())
            {
                await query.ExecuteUpdateAsync(setColumns);
                return;
            }

            foreach (var entity in await query.ToListAsync())
                applyTracked(entity);
        }
    }
}
