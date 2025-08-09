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

        /// <summary>
        /// Create a new category
        /// </summary>
        /// <param name="categoryDto">The category data</param>
        /// <returns>The created category DTO</returns>
        Task<CategoryDto> CreateCategoryAsync(CategoryDto categoryDto);

        /// <summary>
        /// Update an existing category
        /// </summary>
        /// <param name="id">The category ID</param>
        /// <param name="categoryDto">The updated category data</param>
        /// <returns>The updated category DTO</returns>
        Task<CategoryDto?> UpdateCategoryAsync(int id, CategoryDto categoryDto);

        /// <summary>
        /// Delete a category
        /// </summary>
        /// <param name="id">The category ID</param>
        /// <returns>True if deleted successfully</returns>
        Task<bool> DeleteCategoryAsync(int id);
    }
}