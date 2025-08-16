namespace VoxSpend.Core.DTOs
{
    /// <summary>
    /// Simplified transfer request for the new two-step flow
    /// Separated from the complex TransferRequest used internally
    /// </summary>
    public class SimpleTransferRequest
    {
        /// <summary>
        /// Source account ID
        /// </summary>
        public int FromAccountId { get; set; }

        /// <summary>
        /// Destination account ID
        /// </summary>
        public int ToAccountId { get; set; }

        /// <summary>
        /// Amount to transfer in source currency
        /// </summary>
        public decimal Amount { get; set; }

        /// <summary>
        /// Exchange rate to use (required if currencies differ)
        /// Frontend gets this from currency API first
        /// </summary>
        public decimal? ExchangeRate { get; set; }

        /// <summary>
        /// Optional description for the transfer
        /// </summary>
        public string? Description { get; set; }
    }

    /// <summary>
    /// Response for transfer execution
    /// </summary>
    public class SimpleTransferResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public long? TransferRecordId { get; set; }
        public decimal AmountTransferred { get; set; }
        public decimal ConvertedAmount { get; set; }
        public string FromCurrency { get; set; } = string.Empty;
        public string ToCurrency { get; set; } = string.Empty;
        public decimal? ExchangeRateUsed { get; set; }
    }
}