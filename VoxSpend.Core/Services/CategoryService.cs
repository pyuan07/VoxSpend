using AutoMapper;
using VoxSpend.Core.DTOs;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Mapping;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Interfaces.Repositories;

namespace VoxSpend.Core.Services
{
    /// <summary>
    /// Implementation of the category service.
    /// Visibility: system categories (UserId == null) plus the caller's own; only own, non-system
    /// categories can be changed. Results are cached per user.
    /// </summary>
    public class CategoryService : ICategoryService
    {
        private readonly ICategoryRepository _categoryRepository;
        private readonly IMapper _mapper;
        private readonly ICacheService _cacheService;
        private const string CACHE_KEY_PREFIX = "categories:user:";
        private static readonly TimeSpan CacheExpiration = TimeSpan.FromMinutes(30);

        public CategoryService(ICategoryRepository categoryRepository, IMapper mapper, ICacheService cacheService)
        {
            _categoryRepository = categoryRepository ?? throw new ArgumentNullException(nameof(categoryRepository));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            _cacheService = cacheService ?? throw new ArgumentNullException(nameof(cacheService));
        }

        /// <summary>
        /// Get system categories plus the user's own categories
        /// </summary>
        public async Task<IEnumerable<CategoryDto>> GetCategoriesAsync(Guid userId)
        {
            var cacheKey = CacheKey(userId);
            var cachedCategories = await _cacheService.GetAsync<List<CategoryDto>>(cacheKey);
            if (cachedCategories != null)
            {
                return cachedCategories;
            }

            var categories = await _categoryRepository.FindAsync(c => c.UserId == null || c.UserId == userId);
            var categoryDtos = categories.Select(e => e.MapTo<Category, CategoryDto>(_mapper)).ToList();

            await _cacheService.SetAsync(cacheKey, categoryDtos, CacheExpiration);

            return categoryDtos;
        }

        /// <summary>
        /// Get a category by ID if it is a system category or belongs to the user
        /// </summary>
        public async Task<CategoryDto?> GetCategoryByIdAsync(int id, Guid userId)
        {
            var categories = await GetCategoriesAsync(userId);
            return categories.FirstOrDefault(c => c.Id == id);
        }

        /// <summary>
        /// Create a category owned by the user. Clients cannot create system categories.
        /// </summary>
        public async Task<CategoryDto> CreateCategoryAsync(CategoryDto categoryDto, Guid userId)
        {
            var category = categoryDto.MapTo<CategoryDto, Category>(_mapper);
            category.Id = 0;
            category.UserId = userId;
            category.IsSystem = false;

            var createdCategory = await _categoryRepository.AddAsync(category);
            await _cacheService.RemoveAsync(CacheKey(userId));

            return createdCategory.MapTo<Category, CategoryDto>(_mapper);
        }

        /// <summary>
        /// Update one of the user's own categories. Returns null if not found, not owned, or a system category.
        /// </summary>
        public async Task<CategoryDto?> UpdateCategoryAsync(int id, CategoryDto categoryDto, Guid userId)
        {
            var existingCategory = await GetOwnedCategoryAsync(id, userId);
            if (existingCategory == null)
            {
                return null;
            }

            existingCategory.Name = categoryDto.Name;
            existingCategory.Description = categoryDto.Description;
            existingCategory.Icon = categoryDto.Icon;
            existingCategory.Color = categoryDto.Color;
            existingCategory.Symbol = categoryDto.Symbol;
            existingCategory.Type = categoryDto.Type;

            await _categoryRepository.UpdateAsync(existingCategory);
            await _cacheService.RemoveAsync(CacheKey(userId));

            return existingCategory.MapTo<Category, CategoryDto>(_mapper);
        }

        /// <summary>
        /// Delete one of the user's own categories. System and other users' categories cannot be deleted.
        /// </summary>
        public async Task<bool> DeleteCategoryAsync(int id, Guid userId)
        {
            var category = await GetOwnedCategoryAsync(id, userId);
            if (category == null)
            {
                return false;
            }

            await _categoryRepository.DeleteAsync(category);
            await _cacheService.RemoveAsync(CacheKey(userId));

            return true;
        }

        public async Task<CategoryDto> GetOrCreateSystemCategoryAsync(CategoryDto template)
        {
            var existing = await _categoryRepository.FirstOrDefaultAsync(c => c.UserId == null && c.Name == template.Name);
            if (existing != null)
            {
                return existing.MapTo<Category, CategoryDto>(_mapper);
            }

            var category = template.MapTo<CategoryDto, Category>(_mapper);
            category.Id = 0;
            category.UserId = null;
            category.IsSystem = true;

            var created = await _categoryRepository.AddAsync(category);
            // Every user's cached list includes system categories
            await _cacheService.RemoveByPatternAsync($"{CACHE_KEY_PREFIX}*");

            return created.MapTo<Category, CategoryDto>(_mapper);
        }

        private async Task<Category?> GetOwnedCategoryAsync(int id, Guid userId)
        {
            var category = await _categoryRepository.GetByIdAsync(id);
            if (category == null || category.IsSystem || category.UserId != userId)
            {
                return null;
            }

            return category;
        }

        private static string CacheKey(Guid userId) => $"{CACHE_KEY_PREFIX}{userId}";
    }
}
