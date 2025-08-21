using VoxSpend.Core.Dtos;
using VoxSpend.Core.DTOs;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;
using VoxSpend.Data.Interfaces.Repositories;

namespace VoxSpend.Core.Interfaces;

/// <summary>
/// Service interface for managing recurring transactions
/// </summary>
public interface IRecurringTransactionService
{
    /// <summary>
    /// Get recurring transaction by ID for a specific user
    /// </summary>
    Task<RecurringTransactionDto?> GetRecurringTransactionByIdAsync(long id, Guid userId);

    /// <summary>
    /// Get filtered, sorted, and paginated recurring transactions for a user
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
    /// Delete a recurring transaction
    /// </summary>
    Task<bool> DeleteRecurringTransactionAsync(long id, Guid userId);

    /// <summary>
    /// Pause a recurring transaction
    /// </summary>
    Task<RecurringTransactionDto> PauseRecurringTransactionAsync(long id, Guid userId);

    /// <summary>
    /// Resume a paused recurring transaction
    /// </summary>
    Task<RecurringTransactionDto> ResumeRecurringTransactionAsync(long id, Guid userId);

    /// <summary>
    /// Get pending executions requiring approval for a user
    /// </summary>
    Task<IEnumerable<RecurringTransactionExecutionDto>> GetPendingExecutionsAsync(Guid userId);

    /// <summary>
    /// Get execution history for a specific recurring transaction
    /// </summary>
    Task<PagedResult<RecurringTransactionExecutionDto>> GetExecutionHistoryAsync(long recurringTransactionId, Guid userId, int pageNumber = 1, int pageSize = 50);

    /// <summary>
    /// Approve a pending execution
    /// </summary>
    Task<RecurringTransactionExecutionDto> ApproveExecutionAsync(long executionId, ApproveExecutionDto approvalDto, Guid userId);

    /// <summary>
    /// Reject a pending execution
    /// </summary>
    Task<RecurringTransactionExecutionDto> RejectExecutionAsync(long executionId, RejectExecutionDto rejectionDto, Guid userId);

    /// <summary>
    /// Execute a recurring transaction manually (create actual transaction)
    /// </summary>
    Task<Transaction> ExecuteRecurringTransactionAsync(long executionId, Guid userId);

    /// <summary>
    /// Process due recurring transactions (called by background service)
    /// </summary>
    Task ProcessDueRecurringTransactionsAsync();

    /// <summary>
    /// Calculate and update next execution dates for active recurring transactions
    /// </summary>
    Task CalculateNextExecutionDatesAsync();

    /// <summary>
    /// Get upcoming executions for the next N days
    /// </summary>
    Task<IEnumerable<RecurringTransactionExecutionDto>> GetUpcomingExecutionsAsync(Guid userId, int daysAhead = 30);

    /// <summary>
    /// Get execution summary/statistics for a recurring transaction
    /// </summary>
    Task<ExecutionSummaryDto> GetExecutionSummaryAsync(long recurringTransactionId, Guid userId);

    /// <summary>
    /// Bulk approve multiple executions
    /// </summary>
    Task<IEnumerable<RecurringTransactionExecutionDto>> BulkApproveExecutionsAsync(List<long> executionIds, Guid userId);

    /// <summary>
    /// Bulk reject multiple executions
    /// </summary>
    Task<IEnumerable<RecurringTransactionExecutionDto>> BulkRejectExecutionsAsync(List<long> executionIds, string reason, Guid userId);

    /// <summary>
    /// Get recurring transactions by category
    /// </summary>
    Task<IEnumerable<RecurringTransactionDto>> GetRecurringTransactionsByCategoryAsync(int categoryId, Guid userId);

    /// <summary>
    /// Get recurring transactions by account
    /// </summary>
    Task<IEnumerable<RecurringTransactionDto>> GetRecurringTransactionsByAccountAsync(int accountId, Guid userId);

}