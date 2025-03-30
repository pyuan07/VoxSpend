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
    }
} 