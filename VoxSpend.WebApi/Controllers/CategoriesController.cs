using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VoxSpend.Core.DTOs;
using VoxSpend.Core.Interfaces;
using VoxSpend.WebApi.Models.Common;

namespace VoxSpend.WebApi.Controllers
{
    [Produces("application/json")]
    public class CategoriesController : BaseController
    {
        private readonly ICategoryService _categoryService;

        public CategoriesController(ICategoryService categoryService)
        {
            _categoryService = categoryService ?? throw new ArgumentNullException(nameof(categoryService));
        }
        
        [HttpGet]
        public async Task<IActionResult> GetCategories()
        {
            var categories = await _categoryService.GetCategoriesWithUsageAsync(GetCurrentUserId());
            return Ok(ApiResponse<IEnumerable<CategoryDto>>.IsSuccess(categories, "Categories retrieved successfully"));
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetCategory(int id)
        {
            var category = await _categoryService.GetCategoryByIdAsync(id, GetCurrentUserId());
                
            if (category == null)
            {
                return NotFound(ApiResponse.IsError("Category not found"));
            }
                
            return Ok(ApiResponse<CategoryDto>.IsSuccess(category, $"Categories (id: {id}) retrieved successfully"));
        }

        [HttpPost]
        public async Task<IActionResult> CreateCategory([FromBody] CategoryDto categoryDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ApiResponse.IsError("Invalid category data"));
            }

            var createdCategory = await _categoryService.CreateCategoryAsync(categoryDto, GetCurrentUserId());
            return CreatedAtAction(nameof(GetCategory), new { id = createdCategory.Id }, 
                ApiResponse<CategoryDto>.IsSuccess(createdCategory, "Category created successfully"));
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateCategory(int id, [FromBody] CategoryDto categoryDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ApiResponse.IsError("Invalid category data"));
            }

            var updatedCategory = await _categoryService.UpdateCategoryAsync(id, categoryDto, GetCurrentUserId());
            if (updatedCategory == null)
            {
                return NotFound(ApiResponse.IsError("Category not found"));
            }

            return Ok(ApiResponse<CategoryDto>.IsSuccess(updatedCategory, "Category updated successfully"));
        }

        /// <summary>
        /// Deletes one of the user's categories. <paramref name="moveTo"/> (a category id of the same type)
        /// moves its transactions, recurring rules and budgets there first; without it a used category is a 400.
        /// </summary>
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteCategory(int id, [FromQuery] int? moveTo = null)
        {
            var deleted = await _categoryService.DeleteCategoryAsync(id, GetCurrentUserId(), moveTo);
            if (!deleted)
            {
                return NotFound(ApiResponse.IsError("Category not found or cannot be deleted"));
            }

            return Ok(ApiResponse.IsSuccess("Category deleted successfully"));
        }
    }
} 