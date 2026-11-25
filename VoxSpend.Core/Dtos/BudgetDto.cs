using System.ComponentModel.DataAnnotations;

namespace VoxSpend.Core.Dtos
{
    /// <summary>
    /// A monthly spending limit for one expense category. The amount is in the user's default currency.
    /// </summary>
    public class BudgetDto
    {
        public int Id { get; set; }
        public int CategoryId { get; set; }
        public string? CategoryName { get; set; }
        public string? CategoryIcon { get; set; }
        public string? CategoryColor { get; set; }
        public decimal Amount { get; set; }
        public string? Notes { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
        public DateTimeOffset UpdatedAt { get; set; }
    }

    /// <summary>
    /// Body for creating or updating a monthly category budget
    /// </summary>
    public class SaveBudgetDto
    {
        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "A category is required")]
        public int? CategoryId { get; set; }

        [Required]
        [Range(0.01, 999_999_999_999.99, ErrorMessage = "Amount must be greater than 0")]
        public decimal Amount { get; set; }

        [StringLength(500)]
        public string? Notes { get; set; }
    }

    /// <summary>
    /// Budget state values returned by the status endpoint
    /// </summary>
    public static class BudgetStates
    {
        public const string Ok = "ok";
        public const string Warning = "warning";
        public const string Exceeded = "exceeded";

        /// <summary>Spending share (in percent) from which a budget is in the warning state.</summary>
        public const decimal WarningPercent = 80m;

        /// <summary>Spending share (in percent) from which a budget is exceeded.</summary>
        public const decimal ExceededPercent = 100m;
    }

    /// <summary>
    /// Spending against every budget of the user for one calendar month
    /// </summary>
    public class BudgetStatusDto
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public string TimeZone { get; set; } = string.Empty;
        public string Currency { get; set; } = string.Empty;
        public int WarningCount { get; set; }
        public int ExceededCount { get; set; }
        public List<BudgetStatusItemDto> Items { get; set; } = new();
    }

    /// <summary>
    /// Spending against one budget for one month. Amounts are in the user's default currency.
    /// </summary>
    public class BudgetStatusItemDto
    {
        public int BudgetId { get; set; }
        public int CategoryId { get; set; }
        public string? CategoryName { get; set; }
        public string? CategoryIcon { get; set; }
        public string? CategoryColor { get; set; }
        public decimal Limit { get; set; }
        public decimal Spent { get; set; }

        /// <summary>Limit minus spent; negative when the budget is exceeded.</summary>
        public decimal Remaining { get; set; }

        /// <summary>Spent as a percentage of the limit, rounded to one decimal.</summary>
        public decimal Percent { get; set; }

        /// <summary>One of <see cref="BudgetStates"/>: ok, warning (≥80%) or exceeded (≥100%).</summary>
        public string State { get; set; } = BudgetStates.Ok;
    }
}
