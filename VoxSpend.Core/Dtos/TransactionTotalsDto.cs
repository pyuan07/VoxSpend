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
        /// <summary>Largest categories first (expense and income separately): every category, one row per currency.</summary>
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

namespace VoxSpend.Core.DTOs
{
    /// <summary>
    /// A transaction in one currency on an account in another that has no account-currency amount, so its
    /// balance effect was applied 1:1 (e.g. 20 USD taking RM20). Listed for the user to review and fix.
    /// </summary>
    public class CurrencyMismatchDto
    {
        public long Id { get; set; }
        public string Description { get; set; } = string.Empty;
        public DateTimeOffset TransactionDate { get; set; }
        public decimal Amount { get; set; }
        public string Currency { get; set; } = string.Empty;
        public int AccountId { get; set; }
        public string AccountName { get; set; } = string.Empty;
        public string AccountCurrency { get; set; } = string.Empty;
        /// <summary>What the balance moved by, in the account's currency (the 1:1 figure).</summary>
        public decimal AppliedAmount { get; set; }
        /// <summary>The amount at the rate of the transaction's day; null when no rate is stored.</summary>
        public decimal? SuggestedAccountAmount { get; set; }
    }
}
