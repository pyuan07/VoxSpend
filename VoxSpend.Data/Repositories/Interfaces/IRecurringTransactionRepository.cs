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
    /// Get active recurring transactions that are due for execution
    /// </summary>
    Task<IEnumerable<RecurringTransaction>> GetActiveRecurringTransactionsDueForExecutionAsync(DateTimeOffset currentDate);

    /// <summary>
    /// Get a recurring transaction (with category and account) only if it belongs to <paramref name="userId"/>
    /// </summary>
    Task<RecurringTransaction?> GetByIdForUserAsync(long id, Guid userId);
}