using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;

namespace VoxSpend.Data.Interfaces.Repositories;

/// <summary>
/// Repository interface for RecurringTransaction entity operations
/// </summary>
public interface IRecurringTransactionRepository : IRepository<RecurringTransaction>
{
    /// <summary>
    /// Get recurring transactions for a specific user with pagination and filtering
    /// </summary>
    Task<IEnumerable<RecurringTransaction>> GetUserRecurringTransactionsAsync(Guid userId, RecurringTransactionStatus? status = null, int skip = 0, int take = 50);

    /// <summary>
    /// Get recurring transactions due for execution based on next execution date
    /// </summary>
    Task<IEnumerable<RecurringTransaction>> GetDueRecurringTransactionsAsync(DateTimeOffset currentDate);

    /// <summary>
    /// Get active recurring transactions that are due for execution
    /// </summary>
    Task<IEnumerable<RecurringTransaction>> GetActiveRecurringTransactionsDueForExecutionAsync(DateTimeOffset currentDate);

    /// <summary>
    /// Get recurring transactions that need notification (approaching execution date)
    /// </summary>
    Task<IEnumerable<RecurringTransaction>> GetRecurringTransactionsNeedingNotificationAsync(DateTimeOffset currentDate);

    /// <summary>
    /// Update the next execution date for a recurring transaction
    /// </summary>
    Task UpdateNextExecutionDateAsync(long recurringTransactionId, DateTimeOffset nextDate);

    /// <summary>
    /// Update execution count and last executed date
    /// </summary>
    Task UpdateExecutionCountAsync(long recurringTransactionId, DateTimeOffset lastExecutedDate);

    /// <summary>
    /// Get recurring transactions by category
    /// </summary>
    Task<IEnumerable<RecurringTransaction>> GetByCategoryAsync(int categoryId, Guid userId);

    /// <summary>
    /// Get recurring transactions by account
    /// </summary>
    Task<IEnumerable<RecurringTransaction>> GetByAccountAsync(int accountId, Guid userId);

    /// <summary>
    /// Get active recurring transactions count for a user
    /// </summary>
    Task<int> GetActiveCountAsync(Guid userId);

    /// <summary>
    /// Get a recurring transaction (with category and account) only if it belongs to <paramref name="userId"/>
    /// </summary>
    Task<RecurringTransaction?> GetByIdForUserAsync(long id, Guid userId);
}