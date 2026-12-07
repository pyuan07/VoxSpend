using VoxSpend.Core.DTOs;

namespace VoxSpend.Core.Interfaces
{
    /// <summary>
    /// Categories are either shared system categories (UserId == null, IsSystem) or owned by one user.
    /// A user can see system categories and their own, and can only modify their own.
    /// </summary>
    public interface ICategoryService
    {
        Task<IEnumerable<CategoryDto>> GetCategoriesAsync(Guid userId);

        /// <summary>
        /// Same list with the user's usage filled in (TransactionCount, RecurringTransactionCount, BudgetCount, TypeLocked).
        /// Counts are read fresh on every call; use it for the category management screen only.
        /// </summary>
        Task<IEnumerable<CategoryDto>> GetCategoriesWithUsageAsync(Guid userId);
        Task<CategoryDto?> GetCategoryByIdAsync(int id, Guid userId);
        Task<CategoryDto> CreateCategoryAsync(CategoryDto categoryDto, Guid userId);
        Task<CategoryDto?> UpdateCategoryAsync(int id, CategoryDto categoryDto, Guid userId);
        /// <summary>
        /// Deletes one of the user's own categories. With <paramref name="moveToCategoryId"/> its transactions,
        /// recurring rules and budgets move to that category first (same type, visible to the user), in one
        /// database transaction; without it a category in use is refused.
        /// </summary>
        Task<bool> DeleteCategoryAsync(int id, Guid userId, int? moveToCategoryId = null);

        /// <summary>
        /// Returns the shared system category with this name, creating it if needed (e.g. "Transfer").
        /// </summary>
        Task<CategoryDto> GetOrCreateSystemCategoryAsync(CategoryDto template);
    }
}
