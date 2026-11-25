using VoxSpend.Core.Dtos;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;

namespace VoxSpend.Core.Mapping;

public static class RecurringTransactionMappings
{
    public static RecurringTransactionDto ToDto(this RecurringTransaction recurring) => new()
    {
        Id = recurring.Id,
        UserId = recurring.UserId,
        Name = recurring.Name,
        Description = recurring.Description,
        Amount = recurring.Amount,
        Currency = recurring.Currency,
        Type = recurring.Type,
        CategoryId = recurring.CategoryId,
        CategoryName = recurring.Category?.Name,
        CategoryIcon = recurring.Category?.Icon ?? string.Empty,
        CategoryColor = recurring.Category?.Color ?? string.Empty,
        CategorySymbol = recurring.Category?.Symbol ?? string.Empty,
        AccountId = recurring.AccountId,
        AccountName = recurring.Account?.Name,
        Pattern = recurring.Pattern,
        RecurrenceInterval = recurring.RecurrenceInterval,
        StartDate = recurring.StartDate,
        EndDate = recurring.EndDate,
        RequiresApproval = recurring.RequiresApproval,
        DaysBeforeNotification = recurring.DaysBeforeNotification,
        Status = recurring.Status,
        LastExecutedDate = recurring.LastExecutedDate,
        NextExecutionDate = recurring.NextExecutionDate,
        ExecutionCount = recurring.ExecutionCount,
        Notes = recurring.Notes,
        CreatedAt = recurring.CreatedAt,
        UpdatedAt = recurring.UpdatedAt
    };

    /// <summary>
    /// Creates a new, unsaved schedule. Owner and next execution date are set by the caller;
    /// the start date is normalised to UTC.
    /// </summary>
    public static RecurringTransaction ToEntity(this CreateRecurringTransactionDto dto) => new()
    {
        Name = dto.Name,
        Description = dto.Description,
        Amount = dto.Amount,
        Currency = dto.Currency,
        Type = dto.Type,
        CategoryId = dto.CategoryId,
        AccountId = dto.AccountId,
        Pattern = dto.Pattern,
        RecurrenceInterval = dto.RecurrenceInterval,
        StartDate = dto.StartDate.ToUniversalTime(),
        EndDate = dto.EndDate,
        RequiresApproval = dto.RequiresApproval,
        DaysBeforeNotification = dto.DaysBeforeNotification,
        Status = ToStatus(dto.IsEnabled),
        ExecutionCount = 0,
        Notes = dto.Notes
    };

    /// <summary>
    /// Copies the editable fields. StartDate and execution bookkeeping cannot be changed, and
    /// status follows IsEnabled (the DTO's Status field is not trusted).
    /// </summary>
    public static void ApplyTo(this UpdateRecurringTransactionDto dto, RecurringTransaction recurring)
    {
        recurring.Name = dto.Name;
        recurring.Description = dto.Description;
        recurring.Amount = dto.Amount;
        recurring.Currency = dto.Currency;
        recurring.Type = dto.Type;
        recurring.CategoryId = dto.CategoryId;
        recurring.AccountId = dto.AccountId;
        recurring.Pattern = dto.Pattern;
        recurring.RecurrenceInterval = dto.RecurrenceInterval;
        recurring.EndDate = dto.EndDate;
        recurring.RequiresApproval = dto.RequiresApproval;
        recurring.DaysBeforeNotification = dto.DaysBeforeNotification;
        recurring.Status = ToStatus(dto.IsEnabled);
        recurring.Notes = dto.Notes;
    }

    /// <summary>
    /// Navigation properties (RecurringTransaction, Transaction) are not included,
    /// so lists of executions stay small.
    /// </summary>
    public static RecurringTransactionExecutionDto ToDto(this RecurringTransactionExecution execution) => new()
    {
        Id = execution.Id,
        RecurringTransactionId = execution.RecurringTransactionId,
        TransactionId = execution.TransactionId,
        ScheduledDate = execution.ScheduledDate,
        ExecutedDate = execution.ExecutedDate,
        Status = execution.Status,
        ExecutedAmount = execution.ExecutedAmount,
        Notes = execution.Notes,
        StatusReason = execution.StatusReason,
        ProcessedByUserId = execution.ProcessedByUserId,
        CreatedAt = execution.CreatedAt,
        UpdatedAt = execution.UpdatedAt
    };

    private static RecurringTransactionStatus ToStatus(bool isEnabled) =>
        isEnabled ? RecurringTransactionStatus.Active : RecurringTransactionStatus.Paused;
}
