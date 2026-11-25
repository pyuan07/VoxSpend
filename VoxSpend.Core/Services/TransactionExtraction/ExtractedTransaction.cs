namespace VoxSpend.Core.Services.TransactionExtraction
{
    /// <summary>The JSON shape the AI is asked to return.</summary>
    public sealed class ExtractionResponse
    {
        public List<ExtractedTransaction> Transactions { get; set; } = new();
    }

    /// <summary>
    /// One transaction exactly as the AI returned it. Every field is loosely typed on purpose:
    /// the model can get things wrong, and <see cref="ExtractedTransactionMapper"/> decides what to keep.
    /// </summary>
    public sealed class ExtractedTransaction
    {
        public string? Description { get; set; }
        public decimal? Amount { get; set; }
        public string? Currency { get; set; }
        public string? Type { get; set; }
        public string? Date { get; set; }
        public string? Time { get; set; }
        public int? CategoryId { get; set; }
        public int? AccountId { get; set; }
        public string? Notes { get; set; }
        public string? SourceText { get; set; }
        public double? Confidence { get; set; }
    }
}
