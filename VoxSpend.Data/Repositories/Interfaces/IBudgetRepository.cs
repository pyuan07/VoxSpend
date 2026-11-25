using VoxSpend.Data.Entities;
using VoxSpend.Data.Interfaces.Repositories;

namespace VoxSpend.Data.Interfaces.Repositories
{
    /// <summary>
    /// Repository interface for Budget entity
    /// </summary>
    public interface IBudgetRepository : IRepository<Budget>
    {
        /// <summary>
        /// Gets all active budgets for a user
        /// </summary>
        Task<IEnumerable<Budget>> GetActiveBudgetsAsync(Guid userId);

        /// <summary>
        /// Gets budgets for a specific category and user
        /// </summary>
        Task<IEnumerable<Budget>> GetBudgetsByCategoryAsync(Guid userId, int categoryId);

        /// <summary>
        /// Gets budget by user ID and category ID
        /// </summary>
        Task<Budget?> GetBudgetAsync(Guid userId, int? categoryId, string period);

        /// <summary>
        /// Gets a budget with its category, only if it belongs to the user
        /// </summary>
        Task<Budget?> GetUserBudgetAsync(int id, Guid userId);
    }
}