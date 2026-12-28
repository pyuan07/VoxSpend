using System.Text.Json.Serialization;

namespace VoxSpend.Core.DTOs
{
    /// <summary>
    /// DTO for Tag data
    /// </summary>
    public class TagDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string Color { get; set; } = "#6B7280";
        public DateTimeOffset CreatedAt { get; set; }
        public DateTimeOffset UpdatedAt { get; set; }

        /// <summary>How many transactions carry this tag; filled in by the tag list only.</summary>
        public int TransactionCount { get; set; }
    }

    /// <summary>
    /// DTO for creating a new tag
    /// </summary>
    public class CreateTagDto
    {
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string Color { get; set; } = "#6B7280";
    }

    /// <summary>
    /// DTO for updating an existing tag
    /// </summary>
    public class UpdateTagDto
    {
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string Color { get; set; } = "#6B7280";
    }

    /// <summary>
    /// DTO for tag suggestions in autocomplete
    /// </summary>
    public class TagSuggestionDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Color { get; set; } = "#6B7280";
        public int UsageCount { get; set; } // How many times this tag has been used
    }
}