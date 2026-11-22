using VoxSpend.Core.Dtos;
using VoxSpend.Core.DTOs;

namespace VoxSpend.Core.Interfaces;

/// <summary>
/// Service interface for managing recurring transactions. Every user-facing method is scoped
/// to <c>userId</c>: rules and executions of other users are reported as not found.
/// </summary>
public interface IRecurringTransactionService
{
    /// <summary>
    /// Get recurring transaction by ID for a specific user
    /// </summary>
    Task<RecurringTransactionDto?> GetRecurringTransactionByIdAsync(long id, Guid userId);

    /// <summary>
    /// Get filtered and paginated recurring transactions for a user
    /// </summary>
    Task<PagedResult<RecurringTransactionDto>> GetUserRecurringTransactionsAsync(Guid userId, RecurringTransactionFilterDto filter);

    /// <summary>
    /// Create a new recurring transaction
    /// </summary>
    Task<RecurringTransactionDto> CreateRecurringTransactionAsync(CreateRecurringTransactionDto createDto, Guid userId);

    /// <summary>
    /// Update an existing recurring transaction
    /// </summary>
    Task<RecurringTransactionDto> UpdateRecurringTransactionAsync(long id, UpdateRecurringTransactionDto updateDto, Guid userId);

    /// <summary>
    /// Delete a recurring transaction (transactions it already created are kept)
    /// </summary>
    Task<bool> DeleteRecurringTransactionAsync(long id, Guid userId);

    /// <summary>
    /// Pause an active recurring transaction
    /// </summary>
    Task<RecurringTransactionDto> PauseRecurringTransactionAsync(long id, Guid userId);

    /// <summary>
    /// Resume a paused recurring transaction; occurrences missed while paused are skipped
    /// </summary>
    Task<RecurringTransactionDto> ResumeRecurringTransactionAsync(long id, Guid userId);

    /// <summary>
    /// Get occurrences waiting for the user's approval
    /// </summary>
    Task<IEnumerable<RecurringTransactionExecutionDto>> GetPendingExecutionsAsync(Guid userId);

    /// <summary>
    /// Get execution history for a specific recurring transaction
    /// </summary>
    Task<PagedResult<RecurringTransactionExecutionDto>> GetExecutionHistoryAsync(long recurringTransactionId, Guid userId, int pageNumber = 1, int pageSize = 50);

    /// <summary>
    /// Approve a pending occurrence: records its transaction now
    /// </summary>
    Task<RecurringTransactionExecutionDto> ApproveExecutionAsync(long executionId, ApproveExecutionDto approvalDto, Guid userId);

    /// <summary>
    /// Skip a pending occurrence, optionally pausing the rule
    /// </summary>
    Task<RecurringTransactionExecutionDto> RejectExecutionAsync(long executionId, RejectExecutionDto rejectionDto, Guid userId);

    /// <summary>
    /// Generate all due occurrences for all users (called by the background service)
    /// </summary>
    Task ProcessDueRecurringTransactionsAsync(CancellationToken cancellationToken = default);
}
