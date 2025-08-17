using VoxSpend.Data.Enums;

namespace VoxSpend.Data.DTOs
{
    /// <summary>
    /// Summary of a transfer operation showing both sides of the transaction pair
    /// </summary>
    public class TransferSummary
    {
        /// <summary>
        /// Unique identifier linking the transfer transaction pair
        /// </summary>
        public Guid? TransferPairId { get; set; }

        /// <summary>
        /// The outgoing (debit) transaction
        /// </summary>
        public TransactionDto? OutgoingTransaction { get; set; }

        /// <summary>
        /// The incoming (credit) transaction
        /// </summary>
        public TransactionDto? IncomingTransaction { get; set; }

        /// <summary>
        /// Date when the transfer was created
        /// </summary>
        public DateTimeOffset TransferDate { get; set; }

        /// <summary>
        /// Amount debited from source account
        /// </summary>
        public decimal FromAmount { get; set; }

        /// <summary>
        /// Amount credited to destination account
        /// </summary>
        public decimal ToAmount { get; set; }

        /// <summary>
        /// Currency of the source account
        /// </summary>
        public CurrencyCode FromCurrency { get; set; }

        /// <summary>
        /// Currency of the destination account
        /// </summary>
        public CurrencyCode ToCurrency { get; set; }

        /// <summary>
        /// Exchange rate used for currency conversion (if applicable)
        /// </summary>
        public decimal? ExchangeRate { get; set; }

        /// <summary>
        /// Description of the transfer
        /// </summary>
        public string? Description { get; set; }
    }
}