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
        Task<CategoryDto?> GetCategoryByIdAsync(int id, Guid userId);
        Task<CategoryDto> CreateCategoryAsync(CategoryDto categoryDto, Guid userId);
        Task<CategoryDto?> UpdateCategoryAsync(int id, CategoryDto categoryDto, Guid userId);
        Task<bool> DeleteCategoryAsync(int id, Guid userId);

        /// <summary>
        /// Returns the shared system category with this name, creating it if needed (e.g. "Transfer").
        /// </summary>
        Task<CategoryDto> GetOrCreateSystemCategoryAsync(CategoryDto template);
    }
}
