using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using VoxSpend.Core.DTOs;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Mapping;
using VoxSpend.WebApi.Models.Common;

namespace VoxSpend.WebApi.Controllers
{
    /// <summary>
    /// Controller for tag management operations
    /// </summary>
    public class TagsController : BaseController
    {
        private readonly ITagService _tagService;
        private readonly ILogger<TagsController> _logger;

        public TagsController(ITagService tagService, ILogger<TagsController> logger)
        {
            _tagService = tagService;
            _logger = logger;
        }

        /// <summary>
        /// Gets all tags for the current user
        /// </summary>
        /// <returns>List of user's tags</returns>
        [HttpGet]
        public async Task<IActionResult> GetTags()
        {
            try
            {
                var userId = GetCurrentUserId();
                var tags = await _tagService.GetTagsAsync(userId);
                return SuccessResponse(tags);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving tags");
                return HandleException(ex, "Error retrieving tags");
            }
        }

        /// <summary>
        /// Gets tag suggestions for autocomplete
        /// </summary>
        /// <param name="searchTerm">Optional search term to filter suggestions</param>
        /// <param name="limit">Maximum number of suggestions (default: 10)</param>
        /// <returns>List of tag suggestions</returns>
        [HttpGet("suggestions")]
        public async Task<IActionResult> GetTagSuggestions([FromQuery] string? searchTerm = null, [FromQuery] int limit = 10)
        {
            try
            {
                var userId = GetCurrentUserId();
                var suggestions = await _tagService.GetTagSuggestionsAsync(userId, searchTerm, limit);
                return SuccessResponse(suggestions);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving tag suggestions");
                return HandleException(ex, "Error retrieving tag suggestions");
            }
        }

        /// <summary>
        /// Gets a specific tag by ID
        /// </summary>
        /// <param name="id">Tag ID</param>
        /// <returns>Tag details</returns>
        [HttpGet("{id}")]
        public async Task<IActionResult> GetTag(int id)
        {
            try
            {
                var userId = GetCurrentUserId();
                var tag = await _tagService.GetTagByIdAsync(id, userId);

                if (tag == null)
                {
                    return NotFoundResponse("Tag not found");
                }

                return SuccessResponse(tag);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving tag {TagId}", id);
                return HandleException(ex, "Error retrieving tag");
            }
        }

        /// <summary>
        /// Creates a new tag
        /// </summary>
        /// <param name="createTagDto">Tag creation data</param>
        /// <returns>Created tag</returns>
        [HttpPost]
        public async Task<IActionResult> CreateTag([FromBody] CreateTagDto createTagDto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return ValidationErrorResponse();
                }

                var userId = GetCurrentUserId();
                var createdTag = await _tagService.CreateTagAsync(createTagDto, userId);

                return CreatedAtAction(
                    nameof(GetTag),
                    new { id = createdTag.Id },
                    ApiResponse<TagDto>.IsSuccess(createdTag.ToDto(), "Tag created successfully"));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating tag");
                return HandleException(ex, "Error creating tag");
            }
        }

        /// <summary>
        /// Updates an existing tag
        /// </summary>
        /// <param name="id">Tag ID</param>
        /// <param name="updateTagDto">Tag update data</param>
        /// <returns>Success response</returns>
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateTag(int id, [FromBody] UpdateTagDto updateTagDto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return ValidationErrorResponse();
                }

                var userId = GetCurrentUserId();
                var updatedTag = await _tagService.UpdateTagAsync(id, updateTagDto, userId);

                return SuccessResponse(new { id = updatedTag.Id, name = updatedTag.Name }, "Tag updated successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating tag {TagId}", id);
                return HandleException(ex, "Error updating tag");
            }
        }

        /// <summary>
        /// Deletes a tag
        /// </summary>
        /// <param name="id">Tag ID</param>
        /// <returns>Success response</returns>
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteTag(int id)
        {
            try
            {
                var userId = GetCurrentUserId();
                var deleted = await _tagService.DeleteTagAsync(id, userId);

                if (!deleted)
                {
                    return NotFoundResponse("Tag not found");
                }

                return SuccessResponse("Tag deleted successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting tag {TagId}", id);
                return HandleException(ex, "Error deleting tag");
            }
        }
    }
}