using VoxSpend.Core.Dtos;

namespace VoxSpend.Core.Interfaces
{
    /// <summary>
    /// Service interface for Budget operations
    /// </summary>
    public interface IBudgetService
    {
        /// <summary>
        /// Gets all budgets for a user
        /// </summary>
        Task<IEnumerable<BudgetDto>> GetBudgetsAsync(Guid userId, BudgetFilterDto filter);

        /// <summary>
        /// Gets budget by ID
        /// </summary>
        Task<BudgetDto?> GetBudgetByIdAsync(int id, Guid userId);

        /// <summary>
        /// Creates a new budget
        /// </summary>
        Task<BudgetDto> CreateBudgetAsync(CreateBudgetDto createBudgetDto, Guid userId);

        /// <summary>
        /// Updates an existing budget
        /// </summary>
        Task<BudgetDto> UpdateBudgetAsync(int id, UpdateBudgetDto updateBudgetDto, Guid userId);

        /// <summary>
        /// Deletes a budget
        /// </summary>
        Task DeleteBudgetAsync(int id, Guid userId);

        /// <summary>
        /// Gets budget with spending calculations
        /// </summary>
        Task<BudgetDto> GetBudgetWithSpendingAsync(int id, Guid userId);

        /// <summary>
        /// Gets all active budgets with spending data
        /// </summary>
        Task<IEnumerable<BudgetDto>> GetActiveBudgetsWithSpendingAsync(Guid userId);
    }
}