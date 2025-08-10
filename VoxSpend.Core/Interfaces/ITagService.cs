using VoxSpend.Core.DTOs;
using VoxSpend.Data.Entities;

namespace VoxSpend.Core.Interfaces
{
    /// <summary>
    /// Interface for tag management services
    /// </summary>
    public interface ITagService
    {
        /// <summary>
        /// Gets all tags for a user
        /// </summary>
        /// <param name="userId">User ID</param>
        /// <returns>List of user's tags</returns>
        Task<IEnumerable<TagDto>> GetTagsAsync(Guid userId);

        /// <summary>
        /// Gets tag suggestions for autocomplete (sorted by usage count)
        /// </summary>
        /// <param name="userId">User ID</param>
        /// <param name="searchTerm">Optional search term to filter suggestions</param>
        /// <param name="limit">Maximum number of suggestions to return</param>
        /// <returns>List of tag suggestions</returns>
        Task<IEnumerable<TagSuggestionDto>> GetTagSuggestionsAsync(Guid userId, string? searchTerm = null, int limit = 10);

        /// <summary>
        /// Gets a tag by ID
        /// </summary>
        /// <param name="id">Tag ID</param>
        /// <param name="userId">User ID</param>
        /// <returns>Tag DTO or null if not found</returns>
        Task<TagDto?> GetTagByIdAsync(int id, Guid userId);

        /// <summary>
        /// Creates a new tag
        /// </summary>
        /// <param name="createTagDto">Tag creation data</param>
        /// <param name="userId">User ID</param>
        /// <returns>Created tag</returns>
        Task<Tag> CreateTagAsync(CreateTagDto createTagDto, Guid userId);

        /// <summary>
        /// Updates an existing tag
        /// </summary>
        /// <param name="id">Tag ID</param>
        /// <param name="updateTagDto">Tag update data</param>
        /// <param name="userId">User ID</param>
        /// <returns>Updated tag</returns>
        Task<Tag> UpdateTagAsync(int id, UpdateTagDto updateTagDto, Guid userId);

        /// <summary>
        /// Deletes a tag
        /// </summary>
        /// <param name="id">Tag ID</param>
        /// <param name="userId">User ID</param>
        /// <returns>True if deleted successfully</returns>
        Task<bool> DeleteTagAsync(int id, Guid userId);

        /// <summary>
        /// Gets tags by IDs for a specific user
        /// </summary>
        /// <param name="tagIds">List of tag IDs</param>
        /// <param name="userId">User ID</param>
        /// <returns>List of tags</returns>
        Task<IEnumerable<Tag>> GetTagsByIdsAsync(IEnumerable<int> tagIds, Guid userId);

        /// <summary>
        /// Associates tags with a transaction
        /// </summary>
        /// <param name="transactionId">Transaction ID</param>
        /// <param name="tagIds">Tag IDs to associate</param>
        /// <returns>Task</returns>
        Task AssociateTagsWithTransactionAsync(long transactionId, IEnumerable<int> tagIds);

        /// <summary>
        /// Removes tag associations from a transaction
        /// </summary>
        /// <param name="transactionId">Transaction ID</param>
        /// <returns>Task</returns>
        Task RemoveTagsFromTransactionAsync(long transactionId);
    }
}