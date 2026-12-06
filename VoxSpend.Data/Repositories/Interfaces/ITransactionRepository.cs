using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;

namespace VoxSpend.Data.Interfaces.Repositories
{
    /// <summary>
    /// Repository interface for Transaction operations
    /// </summary>
    public interface ITransactionRepository : IRepository<Transaction>
    {

        /// <summary>
        /// Get Transaction summary grouped by category
        /// </summary>
        Task<IDictionary<string, decimal>> GetTransactionSummaryByCategoryAsync(Guid userId, DateTime startDate, DateTime endDate);
        
        /// <summary>
        /// Get Transaction summary grouped by time period (daily, weekly, monthly)
        /// </summary>
        Task<IDictionary<DateTime, decimal>> GetTransactionSummaryByTimeAsync(Guid userId, DateTime startDate, DateTime endDate, string groupBy = "daily");
        
        /// <summary>
        /// Get Transactions by search term (across description, notes, location, etc.)
        /// </summary>
        Task<IReadOnlyList<Transaction>> SearchTransactionsAsync(Guid userId, string searchTerm);
        
        // REMOVED: TransferTransactionsToAccountAsync - Broke expense tracking principles by modifying historical data

        // Transfer-specific queries for Transaction-only approach
        
        /// <summary>
        /// Get transfer transactions for a user, grouped by TransferPairId
        /// </summary>
        Task<IEnumerable<IGrouping<Guid?, Transaction>>> GetTransferTransactionsGroupedAsync(Guid userId);
    }
} 