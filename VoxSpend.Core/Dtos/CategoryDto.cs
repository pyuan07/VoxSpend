using System.ComponentModel.DataAnnotations;
using VoxSpend.Data.Enums;

namespace VoxSpend.Core.DTOs
{
    /// <summary>
    /// Dto for Category entity
    /// </summary>
    public class CategoryDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Icon { get; set; } = string.Empty;
        public string Color { get; set; } = string.Empty;
        public string Symbol { get; set; } = string.Empty;
        public TransactionType Type { get; set; }
        public bool IsSystem { get; set; }
        public int TransactionCount { get; set; }
    }

    /// <summary>
    /// DTO for creating a new category
    /// </summary>
    public class CreateCategoryDto
    {
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Icon { get; set; } = string.Empty;
        public string Color { get; set; } = string.Empty;
        public string Symbol { get; set; } = string.Empty;
        public TransactionType Type { get; set; }
    }

    /// <summary>
    /// DTO for updating an existing category
    /// </summary>
    public class UpdateCategoryDto
    {
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Icon { get; set; } = string.Empty;
        public string Color { get; set; } = string.Empty;
        public string Symbol { get; set; } = string.Empty;
        public TransactionType Type { get; set; }
    }
}
