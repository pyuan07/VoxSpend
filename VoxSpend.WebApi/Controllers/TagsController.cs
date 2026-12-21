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

        public TagsController(ITagService tagService)
        {
            _tagService = tagService;
        }

        /// <summary>
        /// Gets all tags for the current user
        /// </summary>
        /// <returns>List of user's tags</returns>
        [HttpGet]
        public async Task<IActionResult> GetTags()
        {
            var userId = GetCurrentUserId();
            var tags = await _tagService.GetTagsAsync(userId);
            return SuccessResponse(tags);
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
            var userId = GetCurrentUserId();
            var suggestions = await _tagService.GetTagSuggestionsAsync(userId, searchTerm, limit);
            return SuccessResponse(suggestions);
        }

        /// <summary>
        /// Gets a specific tag by ID
        /// </summary>
        /// <param name="id">Tag ID</param>
        /// <returns>Tag details</returns>
        [HttpGet("{id}")]
        public async Task<IActionResult> GetTag(int id)
        {
            var userId = GetCurrentUserId();
            var tag = await _tagService.GetTagByIdAsync(id, userId);

            if (tag == null)
            {
                return NotFoundResponse("Tag not found");
            }

            return SuccessResponse(tag);
        }

        /// <summary>
        /// Creates a new tag
        /// </summary>
        /// <param name="createTagDto">Tag creation data</param>
        /// <returns>Created tag</returns>
        [HttpPost]
        public async Task<IActionResult> CreateTag([FromBody] CreateTagDto createTagDto)
        {
            var userId = GetCurrentUserId();
            var createdTag = await _tagService.CreateTagAsync(createTagDto, userId);

            return CreatedAtAction(
                nameof(GetTag),
                new { id = createdTag.Id },
                ApiResponse<TagDto>.IsSuccess(createdTag.ToDto(), "Tag created successfully"));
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
            var userId = GetCurrentUserId();
            var updatedTag = await _tagService.UpdateTagAsync(id, updateTagDto, userId);

            return SuccessResponse(new { id = updatedTag.Id, name = updatedTag.Name }, "Tag updated successfully");
        }

        /// <summary>
        /// Deletes a tag
        /// </summary>
        /// <param name="id">Tag ID</param>
        /// <returns>Success response</returns>
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteTag(int id)
        {
            var userId = GetCurrentUserId();
            var deleted = await _tagService.DeleteTagAsync(id, userId);

            if (!deleted)
            {
                return NotFoundResponse("Tag not found");
            }

            return SuccessResponse("Tag deleted successfully");
        }
    }
}