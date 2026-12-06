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
    /// Get execution history for a specific recurring transaction
    /// </summary>
    Task<IEnumerable<RecurringTransactionExecution>> GetExecutionHistoryAsync(long recurringTransactionId, int skip = 0, int take = 50);
}