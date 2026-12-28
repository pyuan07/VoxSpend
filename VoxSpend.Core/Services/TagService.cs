using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using VoxSpend.Core.DTOs;

using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Mapping;
using VoxSpend.Data;
using VoxSpend.Data.Entities;

namespace VoxSpend.Core.Services
{
    /// <summary>
    /// Service for managing tags
    /// </summary>
    public class TagService : ITagService
    {
        private readonly AppDbContext _context;
        private readonly ILogger<TagService> _logger;

        public TagService(AppDbContext context, ILogger<TagService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<IEnumerable<TagDto>> GetTagsAsync(Guid userId)
        {
            try
            {
                var tags = await _context.Tags
                    .Where(t => t.UserId == userId)
                    .OrderBy(t => t.Name)
                    .Select(t => new { Tag = t, Count = _context.TransactionTags.Count(tt => tt.TagId == t.Id) })
                    .ToListAsync();

                return tags.Select(t =>
                {
                    var dto = t.Tag.ToDto();
                    dto.TransactionCount = t.Count;
                    return dto;
                }).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting tags for user {UserId}", userId);
                throw;
            }
        }

        public async Task<IEnumerable<TagSuggestionDto>> GetTagSuggestionsAsync(Guid userId, string? searchTerm = null, int limit = 10)
        {
            try
            {
                var query = _context.Tags
                    .Where(t => t.UserId == userId);

                if (!string.IsNullOrWhiteSpace(searchTerm))
                {
                    query = query.Where(t => t.Name.Contains(searchTerm));
                }

                var tags = await query
                    .GroupJoin(_context.TransactionTags,
                        tag => tag.Id,
                        tt => tt.TagId,
                        (tag, transactionTags) => new TagSuggestionDto
                        {
                            Id = tag.Id,
                            Name = tag.Name,
                            Color = tag.Color,
                            UsageCount = transactionTags.Count()
                        })
                    .OrderByDescending(t => t.UsageCount)
                    .ThenBy(t => t.Name)
                    .Take(limit)
                    .ToListAsync();

                return tags;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting tag suggestions for user {UserId}", userId);
                throw;
            }
        }

        public async Task<TagDto?> GetTagByIdAsync(int id, Guid userId)
        {
            try
            {
                var tag = await _context.Tags
                    .FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId);

                return tag != null ? tag.ToDto() : null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting tag {TagId} for user {UserId}", id, userId);
                throw;
            }
        }

        public async Task<Tag> CreateTagAsync(CreateTagDto createTagDto, Guid userId)
        {
            try
            {
                // Check if tag with same name already exists for user
                var existingTag = await _context.Tags
                    .FirstOrDefaultAsync(t => t.UserId == userId && t.Name.ToLower() == createTagDto.Name.ToLower());

                if (existingTag != null)
                {
                    throw new InvalidOperationException($"Tag with name '{createTagDto.Name}' already exists");
                }

                var tag = createTagDto.ToEntity();
                tag.UserId = userId;

                _context.Tags.Add(tag);
                await _context.SaveChangesAsync();

                _logger.LogInformation("Created tag {TagName} for user {UserId}", tag.Name, userId);
                return tag;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating tag for user {UserId}", userId);
                throw;
            }
        }

        public async Task<Tag> UpdateTagAsync(int id, UpdateTagDto updateTagDto, Guid userId)
        {
            try
            {
                var tag = await _context.Tags
                    .FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId);

                if (tag == null)
                {
                    throw new InvalidOperationException($"Tag with ID {id} not found or not accessible");
                }

                // Check if another tag with same name exists (excluding current tag)
                var existingTag = await _context.Tags
                    .FirstOrDefaultAsync(t => t.UserId == userId && 
                                            t.Name.ToLower() == updateTagDto.Name.ToLower() && 
                                            t.Id != id);

                if (existingTag != null)
                {
                    throw new InvalidOperationException($"Tag with name '{updateTagDto.Name}' already exists");
                }

                tag.Name = updateTagDto.Name;
                tag.Description = updateTagDto.Description;
                tag.Color = updateTagDto.Color;

                await _context.SaveChangesAsync();

                _logger.LogInformation("Updated tag {TagId} for user {UserId}", id, userId);
                return tag;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating tag {TagId} for user {UserId}", id, userId);
                throw;
            }
        }

        public async Task<bool> DeleteTagAsync(int id, Guid userId)
        {
            try
            {
                var tag = await _context.Tags
                    .FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId);

                if (tag == null)
                {
                    return false;
                }

                // Remove all transaction associations first
                var transactionTags = await _context.TransactionTags
                    .Where(tt => tt.TagId == id)
                    .ToListAsync();

                _context.TransactionTags.RemoveRange(transactionTags);
                _context.Tags.Remove(tag);

                await _context.SaveChangesAsync();

                _logger.LogInformation("Deleted tag {TagId} for user {UserId}", id, userId);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting tag {TagId} for user {UserId}", id, userId);
                throw;
            }
        }

        public async Task<IEnumerable<Tag>> GetTagsByIdsAsync(IEnumerable<int> tagIds, Guid userId)
        {
            try
            {
                return await _context.Tags
                    .Where(t => t.UserId == userId && tagIds.Contains(t.Id))
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting tags by IDs for user {UserId}", userId);
                throw;
            }
        }

        public async Task AssociateTagsWithTransactionAsync(long transactionId, IEnumerable<int> tagIds)
        {
            try
            {
                // Remove existing associations
                await RemoveTagsFromTransactionAsync(transactionId);

                // Add new associations (once per tag: the database has a unique index on transaction + tag)
                var distinctTagIds = tagIds.Distinct().ToList();
                var transactionTags = distinctTagIds.Select(tagId => new TransactionTag
                {
                    TransactionId = transactionId,
                    TagId = tagId
                }).ToList();

                _context.TransactionTags.AddRange(transactionTags);
                await _context.SaveChangesAsync();

                _logger.LogInformation("Associated {TagCount} tags with transaction {TransactionId}", 
                    distinctTagIds.Count, transactionId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error associating tags with transaction {TransactionId}", transactionId);
                throw;
            }
        }

        public async Task RemoveTagsFromTransactionAsync(long transactionId)
        {
            try
            {
                var existingAssociations = await _context.TransactionTags
                    .Where(tt => tt.TransactionId == transactionId)
                    .ToListAsync();

                _context.TransactionTags.RemoveRange(existingAssociations);
                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error removing tags from transaction {TransactionId}", transactionId);
                throw;
            }
        }
    }
}