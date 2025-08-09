using AutoMapper;
using System.Linq;
using VoxSpend.Core.DTOs;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Mapping;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Repositories.Interfaces;

namespace VoxSpend.Core.Services
{
    /// <summary>
    /// Implementation of the category service
    /// </summary>
    public class CategoryService : ICategoryService
    {
        private readonly ICategoryRepository _categoryRepository;
        private readonly IMapper _mapper;

        public CategoryService(ICategoryRepository categoryRepository, IMapper mapper)
        {
            _categoryRepository = categoryRepository ?? throw new ArgumentNullException(nameof(categoryRepository));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        }

        /// <summary>
        /// Get all categories for a user
        /// </summary>
        public async Task<IEnumerable<CategoryDto>> GetCategoriesAsync()
        {
            var categories = await _categoryRepository.GetAllAsync();
            return categories.Select(e => e.MapTo<Category, CategoryDto>(_mapper)).ToList();
        }

        /// <summary>
        /// Get a category by ID
        /// </summary>
        public async Task<CategoryDto?> GetCategoryByIdAsync(int id)
        {
            var category = await _categoryRepository.GetByIdAsync(id);
            if (category == null)
            {
                return null;
            }
            return category.MapTo<Category, CategoryDto>(_mapper);
        }

        /// <summary>
        /// Create a new category
        /// </summary>
        public async Task<CategoryDto> CreateCategoryAsync(CategoryDto categoryDto)
        {
            var category = categoryDto.MapTo<CategoryDto, Category>(_mapper);
            var createdCategory = await _categoryRepository.AddAsync(category);
            return createdCategory.MapTo<Category, CategoryDto>(_mapper);
        }

        /// <summary>
        /// Update an existing category
        /// </summary>
        public async Task<CategoryDto?> UpdateCategoryAsync(int id, CategoryDto categoryDto)
        {
            var existingCategory = await _categoryRepository.GetByIdAsync(id);
            if (existingCategory == null)
            {
                return null;
            }

            // Map updated properties
            existingCategory.Name = categoryDto.Name;
            existingCategory.Description = categoryDto.Description;
            existingCategory.Icon = categoryDto.Icon;
            existingCategory.Color = categoryDto.Color;
            existingCategory.Symbol = categoryDto.Symbol;
            existingCategory.Type = categoryDto.Type;

            await _categoryRepository.UpdateAsync(existingCategory);
            return existingCategory.MapTo<Category, CategoryDto>(_mapper);
        }

        /// <summary>
        /// Delete a category
        /// </summary>
        public async Task<bool> DeleteCategoryAsync(int id)
        {
            var category = await _categoryRepository.GetByIdAsync(id);
            if (category == null || category.IsSystem)
            {
                return false; // Cannot delete system categories or non-existent categories
            }

            await _categoryRepository.DeleteAsync(category);
            return true;
        }
    }
}