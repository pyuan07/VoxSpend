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

    }
} 