using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;

namespace VoxSpend.Data.Interfaces.Repositories;

/// <summary>
/// Repository interface for RecurringTransactionExecution entity operations
/// </summary>
public interface IRecurringTransactionExecutionRepository : IRepository<RecurringTransactionExecution>
{
    /// <summary>
    /// Get pending executions for a specific user
    /// </summary>
    Task<IEnumerable<RecurringTransactionExecution>> GetPendingExecutionsAsync(Guid userId);

    /// <summary>
    /// Get executions by recurring transaction ID
    /// </summary>
    Task<IEnumerable<RecurringTransactionExecution>> GetByRecurringTransactionIdAsync(long recurringTransactionId);

    /// <summary>
    /// Get executions by status and date range
    /// </summary>
    Task<IEnumerable<RecurringTransactionExecution>> GetByStatusAndDateRangeAsync(ExecutionStatus status, DateTimeOffset? startDate = null, DateTimeOffset? endDate = null);

    /// <summary>
    /// Get upcoming executions (pending and approved) for the next N days
    /// </summary>
    Task<IEnumerable<RecurringTransactionExecution>> GetUpcomingExecutionsAsync(int daysAhead = 30, Guid? userId = null);

    /// <summary>
    /// Update execution status
    /// </summary>
    Task UpdateExecutionStatusAsync(long executionId, ExecutionStatus status, string? statusReason = null);

    /// <summary>
    /// Link execution to created transaction
    /// </summary>
    Task LinkToTransactionAsync(long executionId, long transactionId, decimal executedAmount);

    /// <summary>
    /// Get execution history for a specific recurring transaction
    /// </summary>
    Task<IEnumerable<RecurringTransactionExecution>> GetExecutionHistoryAsync(long recurringTransactionId, int skip = 0, int take = 50);

    /// <summary>
    /// Get failed executions that need retry
    /// </summary>
    Task<IEnumerable<RecurringTransactionExecution>> GetFailedExecutionsForRetryAsync(int maxRetryCount = 3);

    /// <summary>
    /// Clean up old completed executions (for maintenance)
    /// </summary>
    Task<int> CleanupOldExecutionsAsync(DateTimeOffset cutoffDate);
}