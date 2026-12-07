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
        /// <summary>The signed-in user's transactions in this category (filled only by the category list).</summary>
        public int TransactionCount { get; set; }
        /// <summary>The signed-in user's recurring rules in this category (filled only by the category list).</summary>
        public int RecurringTransactionCount { get; set; }
        /// <summary>The signed-in user's budgets in this category (filled only by the category list).</summary>
        public int BudgetCount { get; set; }
        /// <summary>Expense/income can no longer change: something already uses the category.</summary>
        public bool TypeLocked { get; set; }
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
}
