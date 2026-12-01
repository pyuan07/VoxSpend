namespace VoxSpend.Core.DTOs
{
    /// <summary>
    /// Income and expense totals for everything a transaction-list filter matches (not just the loaded page),
    /// so the list can say "this filter: −RM 1,234 · 28 transactions". Transfers are counted but not summed.
    /// </summary>
    public class TransactionTotalsDto
    {
        public int Count { get; set; }
        public List<CurrencyTotalDto> ByCurrency { get; set; } = new();
        /// <summary>Largest categories first (expense and income separately), at most <c>TopCategoryLimit</c>.</summary>
        public List<CategoryTotalDto> TopCategories { get; set; } = new();
    }

    public class CategoryTotalDto
    {
        public int CategoryId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Color { get; set; }
        public string Currency { get; set; } = string.Empty;
        /// <summary>"Expense" or "Income".</summary>
        public string Type { get; set; } = string.Empty;
        public decimal Total { get; set; }
        public int Count { get; set; }
    }

    public class CurrencyTotalDto
    {
        public string Currency { get; set; } = string.Empty;
        public decimal Income { get; set; }
        public decimal Expense { get; set; }
    }
}
