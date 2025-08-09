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
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    [Produces("application/json")]
    public class CategoriesController : ControllerBase
    {
        private readonly ICategoryService _categoryService;

        public CategoriesController(
            ICategoryService categoryService, 
            IHttpContextAccessor httpContextAccessor)
        {
            _categoryService = categoryService ?? throw new ArgumentNullException(nameof(categoryService));
        }
        
        [HttpGet]
        public async Task<IActionResult> GetCategories()
        {
            var categories = await _categoryService.GetCategoriesAsync();
            return Ok(ApiResponse<IEnumerable<CategoryDto>>.IsSuccess(categories, "Categories retrieved successfully"));
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetCategory(int id)
        {
            var category = await _categoryService.GetCategoryByIdAsync(id);
                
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

            var createdCategory = await _categoryService.CreateCategoryAsync(categoryDto);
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

            var updatedCategory = await _categoryService.UpdateCategoryAsync(id, categoryDto);
            if (updatedCategory == null)
            {
                return NotFound(ApiResponse.IsError("Category not found"));
            }

            return Ok(ApiResponse<CategoryDto>.IsSuccess(updatedCategory, "Category updated successfully"));
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteCategory(int id)
        {
            var deleted = await _categoryService.DeleteCategoryAsync(id);
            if (!deleted)
            {
                return NotFound(ApiResponse.IsError("Category not found or cannot be deleted"));
            }

            return Ok(ApiResponse.IsSuccess("Category deleted successfully"));
        }
    }
} 