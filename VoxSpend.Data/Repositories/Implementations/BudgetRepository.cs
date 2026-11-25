using Microsoft.EntityFrameworkCore;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Interfaces.Repositories;

namespace VoxSpend.Data.Repositories.Implementations
{
    /// <summary>
    /// Repository implementation for Budget entity
    /// </summary>
    public class BudgetRepository : Repository<Budget>, IBudgetRepository
    {
        public BudgetRepository(AppDbContext context) : base(context)
        {
        }

        public async Task<IEnumerable<Budget>> GetActiveBudgetsAsync(Guid userId)
        {
            return await _dbContext.Budgets
                .Include(b => b.Category)
                .Where(b => b.UserId == userId && b.IsActive)
                .OrderBy(b => b.StartDate)
                .ToListAsync();
        }

        public async Task<IEnumerable<Budget>> GetBudgetsByCategoryAsync(Guid userId, int categoryId)
        {
            return await _dbContext.Budgets
                .Include(b => b.Category)
                .Where(b => b.UserId == userId && b.CategoryId == categoryId)
                .OrderByDescending(b => b.StartDate)
                .ToListAsync();
        }

        public async Task<Budget?> GetBudgetAsync(Guid userId, int? categoryId, string period)
        {
            return await _dbContext.Budgets
                .Include(b => b.Category)
                .FirstOrDefaultAsync(b => b.UserId == userId 
                    && b.CategoryId == categoryId 
                    && b.Period == period 
                    && b.IsActive);
        }

        public async Task<Budget?> GetUserBudgetAsync(int id, Guid userId)
        {
            return await _dbContext.Budgets
                .Include(b => b.Category)
                .FirstOrDefaultAsync(b => b.Id == id && b.UserId == userId);
        }
    }
}