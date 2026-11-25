using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;

namespace VoxSpend.Data.Interfaces.Repositories;

/// <summary>
/// Repository interface for RecurringTransactionExecution entity operations
/// </summary>
public interface IRecurringTransactionExecutionRepository : IRepository<RecurringTransactionExecution>
{
    /// <summary>
    /// Get an execution with its recurring transaction, only if that rule belongs to <paramref name="userId"/>
    /// </summary>
    Task<RecurringTransactionExecution?> GetByIdForUserAsync(long executionId, Guid userId);

    /// <summary>
    /// Whether an execution already exists for this occurrence
    /// </summary>
    Task<bool> ExistsForOccurrenceAsync(long recurringTransactionId, DateTimeOffset scheduledDate);

    /// <summary>
    /// Atomically moves an execution from <paramref name="from"/> to <paramref name="to"/>.
    /// Returns false when the execution is no longer in <paramref name="from"/> (someone else got there first).
    /// </summary>
    Task<bool> TryTransitionStatusAsync(long executionId, ExecutionStatus from, ExecutionStatus to);

    /// <summary>
    /// Runs <paramref name="operation"/> in one database transaction, inside the context's
    /// execution strategy (so it works with retry-on-failure). On failure the transaction is
    /// rolled back and the change tracker is cleared, so callers must reload what they need
    /// inside <paramref name="operation"/>. Unlike the base repository's version it always opens its
    /// own transaction (also on the in-memory test provider) and resets the context on failure, so the
    /// generator can keep using the same context for the next occurrence.
    /// </summary>
    new Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> operation);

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