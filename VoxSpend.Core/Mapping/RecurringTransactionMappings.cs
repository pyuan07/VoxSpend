using VoxSpend.Core.Dtos;
using VoxSpend.Data.Entities;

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
        TimeZoneId = recurring.TimeZoneId,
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
    /// The rule and transaction are included only when the query loaded them
    /// (pending approvals need the rule, history needs the transaction).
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
        UpdatedAt = execution.UpdatedAt,
        RecurringTransaction = execution.RecurringTransaction?.ToDto(),
        Transaction = execution.Transaction?.ToDto()
    };
}
