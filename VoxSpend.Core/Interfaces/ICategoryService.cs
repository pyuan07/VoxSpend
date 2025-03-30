using VoxSpend.Core.DTOs;

namespace VoxSpend.Core.Interfaces
{
    /// <summary>
    /// Service for managing categories
    /// </summary>
    public interface ICategoryService
    {
        /// <summary>
        /// Get all categories
        /// </summary>
        /// <returns>A collection of category DTOs</returns>
        Task<IEnumerable<CategoryDto>> GetCategoriesAsync();

        /// <summary>
        /// Get a category by ID
        /// </summary>
        /// <param name="id">The category ID</param>
        /// <returns>The category DTO if found</returns>
        Task<CategoryDto?> GetCategoryByIdAsync(int id);
    }
}