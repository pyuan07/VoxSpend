using VoxSpend.Data.Entities;

namespace VoxSpend.Data.Interfaces.Repositories
{
    /// <summary>How many of one user's transactions and recurring rules use a category.</summary>
    public sealed record CategoryUsage(int Transactions, int RecurringTransactions);

    public interface ICategoryRepository : IRepository<Category>
    {
        /// <summary>True when any transaction or recurring transaction still references the category.</summary>
        Task<bool> IsInUseAsync(int categoryId);

        /// <summary>
        /// The user's own transactions and recurring rules per category id. Categories nobody of the user
        /// uses are absent. System categories are shared, so this counts only this user's rows.
        /// </summary>
        Task<IReadOnlyDictionary<int, CategoryUsage>> GetUsageAsync(Guid userId);

        /// <summary>
        /// Moves the user's transactions, recurring transactions and budgets from one category to another.
        /// Run it inside <see cref="IRepository{T}.ExecuteInTransactionAsync{TResult}"/> together with the delete.
        /// </summary>
        Task ReassignAsync(int fromCategoryId, int toCategoryId, Guid userId);
    }
}
