using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using VoxSpend.Core.DTOs;
using VoxSpend.Core.Dtos;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Filters;

namespace VoxSpend.Core.Interfaces
{
    /// <summary>
    /// Service for Transaction operations
    /// </summary>
    public interface ITransactionService
    {
        /// <summary>
        /// Get Transaction by ID
        /// </summary>
        Task<Transaction> GetTransactionByIdAsync(int id, Guid userId);

        /// <summary>
        /// Get filtered, sorted, and paginated Transactions
        /// </summary>
        /// <param name="filter">The filter specification</param>
        /// <returns>Paged result with Transaction DTOs</returns>
        Task<PagedResult<TransactionDto>> GetTransactionsAsync(TransactionFilterSpecification filter);

        /// <summary>
        /// Create multiple transactions in a batch operation
        /// </summary>
        /// <param name="createTransactionDtos">Collection of transaction DTOs to create</param>
        /// <param name="userId">User ID who owns the transactions</param>
        /// <returns>Collection of created transactions</returns>
        Task<IEnumerable<Transaction>> CreateTransactionByBatchAsync(IEnumerable<CreateTransactionDto> createTransactionDtos, Guid userId);

        /// <summary>
        /// Create a new Transaction
        /// </summary>
        Task<Transaction> CreateTransactionAsync(CreateTransactionDto createTransactionDto, Guid userId);

        /// <summary>
        /// Update an existing Transaction
        /// </summary>
        Task<Transaction> UpdateTransactionAsync(long id, UpdateTransactionDto updateTransactionDto, Guid userId);

        /// <summary>
        /// Delete an Transaction
        /// </summary>
        Task<bool> DeleteTransactionAsync(long id, Guid userId);

        /// <summary>
        /// Search Transactions
        /// </summary>
        Task<IEnumerable<Transaction>> SearchTransactionsAsync(Guid userId, string searchTerm);

        /// <summary>
        /// Get Transaction summary by category
        /// </summary>
        Task<IDictionary<string, decimal>> GetTransactionSummaryByCategoryAsync(Guid userId, DateTime startDate, DateTime endDate);

        /// <summary>
        /// Get Transaction summary by time period
        /// </summary>
        Task<IDictionary<DateTime, decimal>> GetTransactionSummaryByTimeAsync(Guid userId, DateTime startDate, DateTime endDate, string groupBy = "daily");

        /// <summary>
        /// Get comprehensive dashboard analytics
        /// </summary>
        Task<DashboardAnalyticsDto> GetDashboardAnalyticsAsync(Guid userId, DateTime startDate, DateTime endDate);

        /// <summary>
        /// Export transactions to CSV format
        /// </summary>
        Task<string> ExportTransactionsToCsvAsync(TransactionFilterSpecification filter);

        /// <summary>
        /// Export transactions to Excel format
        /// </summary>
        Task<byte[]> ExportTransactionsToExcelAsync(TransactionFilterSpecification filter);
    }
}