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
    }

    public class CurrencyTotalDto
    {
        public string Currency { get; set; } = string.Empty;
        public decimal Income { get; set; }
        public decimal Expense { get; set; }
    }
}
