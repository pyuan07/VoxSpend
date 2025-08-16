using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using VoxSpend.Data.Entities;

namespace VoxSpend.Data.Interfaces.Repositories
{
    /// <summary>
    /// Repository interface for Transaction operations
    /// </summary>
    public interface ITransactionRepository : IRepository<Transaction>
    {
        /// <summary>
        /// Get Transactions by date range
        /// </summary>
        Task<IReadOnlyList<Transaction>> GetTransactionsByDateRangeAsync(Guid userId, DateTime startDate, DateTime endDate);
        
        /// <summary>
        /// Get Transactions by category
        /// </summary>
        Task<IReadOnlyList<Transaction>> GetTransactionsByCategoryAsync(Guid userId, int categoryId);
        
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
        
        /// <summary>
        /// Get count of transactions for a specific account
        /// </summary>
        Task<int> GetTransactionCountByAccountAsync(Guid userId, int accountId);
    }
} 