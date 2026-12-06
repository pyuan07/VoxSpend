using VoxSpend.Core.DTOs;
using VoxSpend.Data.Entities;

namespace VoxSpend.Core.Interfaces
{
    /// <summary>
    /// Service for handling account transfers with currency conversion
    /// </summary>
    public interface ITransferService
    {
        /// <summary>
        /// Transfer transactions between accounts with currency conversion
        /// </summary>
        Task<TransferResult> TransferTransactionsAsync(TransferRequest request);

        /// <summary>
        /// Delete account and transfer all transactions to another account
        /// </summary>
        Task<TransferResult> DeleteAccountWithTransferAsync(int accountId, int transferToAccountId, Guid userId);

        /// <summary>
        /// Get transfer history for a user using Transaction-based approach
        /// </summary>
        Task<IReadOnlyList<TransferSummary>> GetTransferHistoryAsync(Guid userId);
    }

    /// <summary>
    /// Request model for transfer operations
    /// </summary>
    public class TransferRequest
    {
        public Guid UserId { get; set; }
        public int FromAccountId { get; set; }
        public int ToAccountId { get; set; }
        public decimal? Amount { get; set; } // Amount to transfer (for amount-based transfers)
        public decimal? CustomExchangeRate { get; set; } // Optional custom rate
        public string? Description { get; set; }
        public string TransferType { get; set; } = "Manual";
        public bool TransferBalance { get; set; } = false; // Whether to transfer entire balance (for delete operations)
        public bool TransferTransactions { get; set; } = false; // Whether to transfer transactions (for delete operations)
        public DateTimeOffset? TransferDate { get; set; } // User's intended transfer date (from browser timezone)
    }

    /// <summary>
    /// Result of a transfer operation
    /// </summary>
    public class TransferResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        // TransferRecordId removed - transfers now tracked via TransferPairId in transactions
        public int TransactionsTransferred { get; set; }
        public decimal BalanceTransferred { get; set; }
        public decimal ConvertedBalance { get; set; }
        public decimal? ExchangeRateUsed { get; set; }
        public string? ErrorDetails { get; set; }
    }
}