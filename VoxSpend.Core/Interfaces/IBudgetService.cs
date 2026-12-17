using VoxSpend.Core.DTOs;

namespace VoxSpend.Core.Interfaces
{
    /// <summary>
    /// Monthly per-category budgets. Every method is scoped to <c>userId</c>: budgets of other users
    /// are reported as not found, and only shared or the user's own expense categories can be used.
    /// </summary>
    public interface IBudgetService
    {
        /// <summary>
        /// Gets all budgets of the user, ordered by category name
        /// </summary>
        Task<IReadOnlyList<BudgetDto>> GetBudgetsAsync(Guid userId);

        /// <summary>
        /// Gets one budget of the user, or null if it does not exist or belongs to someone else
        /// </summary>
        Task<BudgetDto?> GetBudgetByIdAsync(int id, Guid userId);

        /// <summary>
        /// Creates a budget. Throws <see cref="Exceptions.ValidationException"/> if the category is unusable
        /// or already has a budget.
        /// </summary>
        Task<BudgetDto> CreateBudgetAsync(SaveBudgetDto dto, Guid userId);

        /// <summary>
        /// Updates a budget. Throws <see cref="Exceptions.EntityNotFoundException"/> if it is not the user's.
        /// </summary>
        Task<BudgetDto> UpdateBudgetAsync(int id, SaveBudgetDto dto, Guid userId);

        /// <summary>
        /// Deletes a budget. Throws <see cref="Exceptions.EntityNotFoundException"/> if it is not the user's.
        /// </summary>
        Task DeleteBudgetAsync(int id, Guid userId);

        /// <summary>
        /// Spending against each budget for a calendar month in the user's time zone
        /// (IANA or Windows id; UTC if missing or unknown). Only expenses count, converted to the
        /// user's default currency.
        /// </summary>
        Task<BudgetStatusDto> GetStatusAsync(Guid userId, int year, int month, string? timeZoneId);
    }
}
