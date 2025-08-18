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
        private readonly ICacheService _cacheService;
        private const string CACHE_KEY_ALL_CATEGORIES = "categories:all";
        private const string CACHE_KEY_CATEGORY_PREFIX = "category:";
        private static readonly TimeSpan CacheExpiration = TimeSpan.FromMinutes(30);

        public CategoryService(ICategoryRepository categoryRepository, IMapper mapper, ICacheService cacheService)
        {
            _categoryRepository = categoryRepository ?? throw new ArgumentNullException(nameof(categoryRepository));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            _cacheService = cacheService ?? throw new ArgumentNullException(nameof(cacheService));
        }

        /// <summary>
        /// Get all categories for a user
        /// </summary>
        public async Task<IEnumerable<CategoryDto>> GetCategoriesAsync()
        {
            // Try to get from cache first
            var cachedCategories = await _cacheService.GetAsync<List<CategoryDto>>(CACHE_KEY_ALL_CATEGORIES);
            if (cachedCategories != null)
            {
                return cachedCategories;
            }

            // If not in cache, get from database
            var categories = await _categoryRepository.GetAllAsync();
            var categoryDtos = categories.Select(e => e.MapTo<Category, CategoryDto>(_mapper)).ToList();
            
            // Cache the result
            await _cacheService.SetAsync(CACHE_KEY_ALL_CATEGORIES, categoryDtos, CacheExpiration);
            
            return categoryDtos;
        }

        /// <summary>
        /// Get a category by ID
        /// </summary>
        public async Task<CategoryDto?> GetCategoryByIdAsync(int id)
        {
            var cacheKey = $"{CACHE_KEY_CATEGORY_PREFIX}{id}";
            
            // Try to get from cache first
            var cachedCategory = await _cacheService.GetAsync<CategoryDto>(cacheKey);
            if (cachedCategory != null)
            {
                return cachedCategory;
            }

            // If not in cache, get from database
            var category = await _categoryRepository.GetByIdAsync(id);
            if (category == null)
            {
                return null;
            }

            var categoryDto = category.MapTo<Category, CategoryDto>(_mapper);
            
            // Cache the result
            await _cacheService.SetAsync(cacheKey, categoryDto, CacheExpiration);
            
            return categoryDto;
        }

        /// <summary>
        /// Create a new category
        /// </summary>
        public async Task<CategoryDto> CreateCategoryAsync(CategoryDto categoryDto)
        {
            var category = categoryDto.MapTo<CategoryDto, Category>(_mapper);
            var createdCategory = await _categoryRepository.AddAsync(category);
            var result = createdCategory.MapTo<Category, CategoryDto>(_mapper);
            
            // Invalidate cache
            await InvalidateCacheAsync();
            
            return result;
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
            var result = existingCategory.MapTo<Category, CategoryDto>(_mapper);
            
            // Invalidate cache
            await InvalidateCacheAsync();
            
            return result;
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
            
            // Invalidate cache
            await InvalidateCacheAsync();
            
            return true;
        }

        /// <summary>
        /// Invalidate category cache
        /// </summary>
        private async Task InvalidateCacheAsync()
        {
            // Remove all categories cache
            await _cacheService.RemoveAsync(CACHE_KEY_ALL_CATEGORIES);
            
            // Remove individual category cache entries
            await _cacheService.RemoveByPatternAsync($"{CACHE_KEY_CATEGORY_PREFIX}*");
        }
    }
}