using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using VoxSpend.Core.Dtos;
using VoxSpend.Core.DTOs;
using VoxSpend.Core.Exceptions;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Mapping;
using VoxSpend.Core.Services.RecurringTransactions;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;
using VoxSpend.Data.Interfaces.Repositories;

namespace VoxSpend.Core.Services;

/// <summary>
/// Manages recurring transaction rules and generates their transactions.
/// </summary>
/// <remarks>
/// Each occurrence is generated in its own database transaction together with its execution
/// record and the advance of <see cref="RecurringTransaction.NextExecutionDate"/>. An occurrence
/// that already has an execution is never generated again, and the database enforces one
/// execution per (rule, scheduled date), so restarts, catch-up runs and several API instances
/// cannot create duplicates. Transactions are created through <see cref="ITransactionService"/>,
/// so account balances change exactly as they do for manually entered transactions.
/// </remarks>
public class RecurringTransactionService : IRecurringTransactionService
{
    /// <summary>How many occurrences of one rule a single processing run may generate.</summary>
    internal const int MaxOccurrencesPerRun = 50;

    /// <summary>How far in the past a new rule may start (each missed occurrence is generated).</summary>
    internal const int MaxBackfillDays = 366;

    private const int MaxPageSize = 100;
    private const int MaxTransactionDescriptionLength = 200;
    private const int MaxTransactionNotesLength = 500;

    private readonly IRecurringTransactionRepository _ruleRepository;
    private readonly IRecurringTransactionExecutionRepository _executionRepository;
    private readonly ITransactionService _transactionService;
    private readonly IAccountService _accountService;
    private readonly ICategoryRepository _categoryRepository;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<RecurringTransactionService> _logger;

    public RecurringTransactionService(
        IRecurringTransactionRepository ruleRepository,
        IRecurringTransactionExecutionRepository executionRepository,
        ITransactionService transactionService,
        IAccountService accountService,
        ICategoryRepository categoryRepository,
        TimeProvider timeProvider,
        ILogger<RecurringTransactionService> logger)
    {
        _ruleRepository = ruleRepository ?? throw new ArgumentNullException(nameof(ruleRepository));
        _executionRepository = executionRepository ?? throw new ArgumentNullException(nameof(executionRepository));
        _transactionService = transactionService ?? throw new ArgumentNullException(nameof(transactionService));
        _accountService = accountService ?? throw new ArgumentNullException(nameof(accountService));
        _categoryRepository = categoryRepository ?? throw new ArgumentNullException(nameof(categoryRepository));
        _timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    private DateTimeOffset UtcNow => _timeProvider.GetUtcNow();

    #region Rules

    public async Task<RecurringTransactionDto?> GetRecurringTransactionByIdAsync(long id, Guid userId)
    {
        var rule = await _ruleRepository.GetByIdForUserAsync(id, userId);
        return rule == null ? null : rule.ToDto();
    }

    public async Task<PagedResult<RecurringTransactionDto>> GetUserRecurringTransactionsAsync(Guid userId, RecurringTransactionFilterDto filter)
    {
        var page = Math.Max(1, filter.PageNumber);
        var pageSize = Math.Clamp(filter.PageSize, 1, MaxPageSize);
        var status = filter.Status;

        var rules = await _ruleRepository.GetUserRecurringTransactionsAsync(userId, status, (page - 1) * pageSize, pageSize);
        var totalCount = await _ruleRepository.CountAsync(rt => rt.UserId == userId && (status == null || rt.Status == status));

        return new PagedResult<RecurringTransactionDto>
        {
            Items = rules.Select(x => x.ToDto()).ToList(),
            Pagination = new PaginationMetadata
            {
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize,
                TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize)
            }
        };
    }

    public async Task<RecurringTransactionDto> CreateRecurringTransactionAsync(CreateRecurringTransactionDto createDto, Guid userId)
    {
        var timeZone = ResolveTimeZone(createDto.TimeZoneId) ?? TimeZoneInfo.Utc;
        await ValidateOwnershipAsync(createDto.Type, createDto.CategoryId, createDto.AccountId, userId);

        var startDay = RecurrenceSchedule.ToLocalDate(createDto.StartDate, timeZone);
        var today = RecurrenceSchedule.ToLocalDate(UtcNow, timeZone);
        if (startDay < today.AddDays(-MaxBackfillDays))
            throw new ValidationException($"Start date cannot be more than {MaxBackfillDays} days in the past.");

        var rule = new RecurringTransaction
        {
            UserId = userId,
            Name = createDto.Name.Trim(),
            Description = DescriptionOrName(createDto.Description, createDto.Name),
            Amount = createDto.Amount,
            Currency = createDto.Currency,
            Type = createDto.Type,
            CategoryId = createDto.CategoryId,
            AccountId = createDto.AccountId,
            Pattern = createDto.Pattern,
            RecurrenceInterval = createDto.RecurrenceInterval,
            StartDate = RecurrenceSchedule.StartOfLocalDay(startDay, timeZone),
            EndDate = NormalizeEndDate(createDto.EndDate, timeZone),
            TimeZoneId = timeZone.Id,
            RequiresApproval = createDto.RequiresApproval,
            DaysBeforeNotification = createDto.DaysBeforeNotification,
            Status = createDto.IsEnabled ? RecurringTransactionStatus.Active : RecurringTransactionStatus.Paused,
            Notes = createDto.Notes
        };

        if (rule.EndDate.HasValue && rule.EndDate.Value < rule.StartDate)
            throw new ValidationException("End date must be on or after the start date.");

        rule.NextExecutionDate = BuildSchedule(rule).FirstOnOrAfter(rule.StartDate);

        await _ruleRepository.AddAsync(rule);
        _logger.LogInformation("Created recurring transaction {Id} for user {UserId}", rule.Id, userId);

        return await MapRuleAsync(rule.Id, userId);
    }

    public async Task<RecurringTransactionDto> UpdateRecurringTransactionAsync(long id, UpdateRecurringTransactionDto updateDto, Guid userId)
    {
        var rule = await _ruleRepository.GetByIdForUserAsync(id, userId)
            ?? throw new EntityNotFoundException($"Recurring transaction with ID {id} not found.");

        await ValidateOwnershipAsync(updateDto.Type, updateDto.CategoryId, updateDto.AccountId, userId);

        var previousTimeZone = ResolveStoredTimeZone(rule);
        var timeZone = ResolveTimeZone(updateDto.TimeZoneId) ?? previousTimeZone;
        var timeZoneChanged = rule.TimeZoneId != timeZone.Id;

        // StartDate is local midnight in the old zone; read in another zone it can fall on the
        // previous calendar day, so keep the same calendar day at midnight in the new zone.
        var startDate = timeZoneChanged
            ? RecurrenceSchedule.StartOfLocalDay(RecurrenceSchedule.ToLocalDate(rule.StartDate, previousTimeZone), timeZone)
            : rule.StartDate;

        var newEndDate = NormalizeEndDate(updateDto.EndDate, timeZone);
        if (newEndDate.HasValue && newEndDate.Value < startDate)
            throw new ValidationException("End date must be on or after the start date.");

        var scheduleChanged = rule.Pattern != updateDto.Pattern
            || rule.RecurrenceInterval != updateDto.RecurrenceInterval
            || rule.EndDate != newEndDate
            || timeZoneChanged;

        // In a new zone, today's occurrence has a different instant, so the one-execution-per-occurrence
        // rule no longer recognises an occurrence that was already generated today: start after it instead.
        var replanFrom = StartOfToday(timeZone);
        if (timeZoneChanged)
        {
            var lastGenerated = (await _executionRepository.GetExecutionHistoryAsync(rule.Id, 0, 1)).FirstOrDefault();
            if (lastGenerated != null)
            {
                var dayAfter = RecurrenceSchedule.ToLocalDate(lastGenerated.ScheduledDate, previousTimeZone).AddDays(1);
                var afterLastGenerated = RecurrenceSchedule.StartOfLocalDay(dayAfter, timeZone);
                if (afterLastGenerated > replanFrom)
                    replanFrom = afterLastGenerated;
            }
        }

        rule.Name = updateDto.Name.Trim();
        rule.Description = DescriptionOrName(updateDto.Description, updateDto.Name);
        rule.Amount = updateDto.Amount;
        rule.Currency = updateDto.Currency;
        rule.Type = updateDto.Type;
        rule.CategoryId = updateDto.CategoryId;
        rule.AccountId = updateDto.AccountId;
        rule.Pattern = updateDto.Pattern;
        rule.RecurrenceInterval = updateDto.RecurrenceInterval;
        rule.StartDate = startDate;
        rule.EndDate = newEndDate;
        rule.TimeZoneId = timeZone.Id;
        rule.RequiresApproval = updateDto.RequiresApproval;
        rule.DaysBeforeNotification = updateDto.DaysBeforeNotification;
        rule.Notes = updateDto.Notes;

        if (scheduleChanged && rule.Status != RecurringTransactionStatus.Cancelled)
        {
            // Re-plan from today: missed occurrences are not backfilled after an edit. In the same zone an
            // occurrence already generated today is protected by the one-execution-per-occurrence rule.
            var next = BuildSchedule(rule).FirstOnOrAfter(replanFrom);
            rule.NextExecutionDate = next;
            if (next == null)
                rule.Status = RecurringTransactionStatus.Completed;
            else if (rule.Status == RecurringTransactionStatus.Completed)
                rule.Status = RecurringTransactionStatus.Active;
        }

        await _ruleRepository.UpdateAsync(rule);
        return await MapRuleAsync(rule.Id, userId);
    }

    public async Task<bool> DeleteRecurringTransactionAsync(long id, Guid userId)
    {
        var rule = await _ruleRepository.GetByIdForUserAsync(id, userId);
        if (rule == null)
            return false;

        // Executions are removed by cascade; transactions already generated are kept.
        await _ruleRepository.DeleteAsync(rule);
        _logger.LogInformation("Deleted recurring transaction {Id} for user {UserId}", id, userId);
        return true;
    }

    public async Task<RecurringTransactionDto> PauseRecurringTransactionAsync(long id, Guid userId)
    {
        var rule = await _ruleRepository.GetByIdForUserAsync(id, userId)
            ?? throw new EntityNotFoundException($"Recurring transaction with ID {id} not found.");

        if (rule.Status != RecurringTransactionStatus.Active)
            throw new ValidationException("Only active recurring transactions can be paused.");

        rule.Status = RecurringTransactionStatus.Paused;
        await _ruleRepository.UpdateAsync(rule);
        return rule.ToDto();
    }

    public async Task<RecurringTransactionDto> ResumeRecurringTransactionAsync(long id, Guid userId)
    {
        var rule = await _ruleRepository.GetByIdForUserAsync(id, userId)
            ?? throw new EntityNotFoundException($"Recurring transaction with ID {id} not found.");

        if (rule.Status != RecurringTransactionStatus.Paused)
            throw new ValidationException("Only paused recurring transactions can be resumed.");

        // Occurrences that fell while the rule was paused are skipped, not backfilled.
        var schedule = BuildSchedule(rule);
        var from = StartOfToday(schedule.TimeZone);
        if (rule.StartDate > from)
            from = rule.StartDate;

        var next = schedule.FirstOnOrAfter(from);
        rule.NextExecutionDate = next;
        rule.Status = next == null ? RecurringTransactionStatus.Completed : RecurringTransactionStatus.Active;

        await _ruleRepository.UpdateAsync(rule);
        return rule.ToDto();
    }

    #endregion

    #region Executions

    public async Task<IEnumerable<RecurringTransactionExecutionDto>> GetPendingExecutionsAsync(Guid userId)
    {
        var executions = await _executionRepository.GetPendingExecutionsAsync(userId);
        return executions.Select(x => x.ToDto()).ToList();
    }

    public async Task<PagedResult<RecurringTransactionExecutionDto>> GetExecutionHistoryAsync(long recurringTransactionId, Guid userId, int pageNumber = 1, int pageSize = 50)
    {
        _ = await _ruleRepository.GetByIdForUserAsync(recurringTransactionId, userId)
            ?? throw new EntityNotFoundException($"Recurring transaction with ID {recurringTransactionId} not found.");

        var page = Math.Max(1, pageNumber);
        var size = Math.Clamp(pageSize, 1, MaxPageSize);
        var executions = await _executionRepository.GetExecutionHistoryAsync(recurringTransactionId, (page - 1) * size, size);
        var totalCount = await _executionRepository.CountAsync(e => e.RecurringTransactionId == recurringTransactionId);

        return new PagedResult<RecurringTransactionExecutionDto>
        {
            Items = executions.Select(x => x.ToDto()).ToList(),
            Pagination = new PaginationMetadata
            {
                TotalCount = totalCount,
                Page = page,
                PageSize = size,
                TotalPages = (int)Math.Ceiling(totalCount / (double)size)
            }
        };
    }

    public async Task<RecurringTransactionExecutionDto> ApproveExecutionAsync(long executionId, ApproveExecutionDto approvalDto, Guid userId)
    {
        _ = await _executionRepository.GetByIdForUserAsync(executionId, userId)
            ?? throw new EntityNotFoundException($"Execution with ID {executionId} not found.");

        var updatedExecution = await _executionRepository.ExecuteInTransactionAsync(async () =>
        {
            // Claim the execution first: a second approve (double click, second device) finds it taken.
            if (!await _executionRepository.TryTransitionStatusAsync(executionId, ExecutionStatus.Pending, ExecutionStatus.Approved))
                throw new ValidationException("This occurrence has already been processed.");

            var execution = await _executionRepository.GetByIdForUserAsync(executionId, userId)
                ?? throw new EntityNotFoundException($"Execution with ID {executionId} not found.");
            var rule = execution.RecurringTransaction;
            var amount = approvalDto.ModifiedAmount ?? rule.Amount;

            var transaction = await CreateTransactionForOccurrenceAsync(rule, execution.ScheduledDate, amount, approvalDto.Notes);

            execution.Status = ExecutionStatus.Executed;
            execution.TransactionId = transaction.Id;
            execution.ExecutedDate = UtcNow;
            execution.ExecutedAmount = amount;
            execution.ProcessedByUserId = userId;
            if (!string.IsNullOrWhiteSpace(approvalDto.Notes))
                execution.Notes = approvalDto.Notes;
            await _executionRepository.UpdateAsync(execution);

            RecordExecuted(rule, execution.ScheduledDate);
            await _ruleRepository.UpdateAsync(rule);
            return execution;
        });

        return updatedExecution.ToDto();
    }

    public async Task<RecurringTransactionExecutionDto> RejectExecutionAsync(long executionId, RejectExecutionDto rejectionDto, Guid userId)
    {
        _ = await _executionRepository.GetByIdForUserAsync(executionId, userId)
            ?? throw new EntityNotFoundException($"Execution with ID {executionId} not found.");

        if (!await _executionRepository.TryTransitionStatusAsync(executionId, ExecutionStatus.Pending, ExecutionStatus.Cancelled))
            throw new ValidationException("This occurrence has already been processed.");

        var execution = await _executionRepository.GetByIdForUserAsync(executionId, userId)
            ?? throw new EntityNotFoundException($"Execution with ID {executionId} not found.");
        execution.Status = ExecutionStatus.Cancelled;
        execution.StatusReason = rejectionDto.Reason;
        execution.ProcessedByUserId = userId;
        await _executionRepository.UpdateAsync(execution);

        if (rejectionDto.PauseRecurringTransaction && execution.RecurringTransaction.Status == RecurringTransactionStatus.Active)
        {
            await PauseRecurringTransactionAsync(execution.RecurringTransactionId, userId);
            execution.RecurringTransaction.Status = RecurringTransactionStatus.Paused;
        }

        return execution.ToDto();
    }

    #endregion

    #region Generation

    public async Task ProcessDueRecurringTransactionsAsync(CancellationToken cancellationToken = default)
    {
        var now = UtcNow;

        await RepairMissingNextDatesAsync();

        var dueRuleIds = (await _ruleRepository.GetActiveRecurringTransactionsDueForExecutionAsync(now))
            .Select(rt => rt.Id)
            .ToList();

        if (dueRuleIds.Count > 0)
            _logger.LogInformation("Processing {Count} due recurring transactions", dueRuleIds.Count);

        foreach (var ruleId in dueRuleIds)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                await ProcessRuleAsync(ruleId, now);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // One broken rule must not stop the others; it is retried on the next run.
                _logger.LogError(ex, "Failed to process recurring transaction {RuleId}", ruleId);
            }
        }
    }

    /// <summary>
    /// Generates every due occurrence of one rule (up to <see cref="MaxOccurrencesPerRun"/>),
    /// each in its own database transaction.
    /// </summary>
    private async Task ProcessRuleAsync(long ruleId, DateTimeOffset now)
    {
        for (var i = 0; i < MaxOccurrencesPerRun; i++)
        {
            bool more;
            try
            {
                more = await _executionRepository.ExecuteInTransactionAsync(() => GenerateNextOccurrenceAsync(ruleId, now));
            }
            catch (DbUpdateException ex)
            {
                // Most likely another instance generated this occurrence first (unique index on
                // rule + scheduled date). Its transaction wins; ours was rolled back.
                _logger.LogInformation(ex, "Recurring transaction {RuleId} was processed concurrently; skipping this run", ruleId);
                return;
            }
            catch (DomainException ex)
            {
                // The rule can no longer produce a transaction (e.g. its account was removed).
                // Record a single failure for this run and advance the schedule without looping over remaining overdue occurrences.
                await RecordFailedOccurrenceAsync(ruleId, ex.Message);
                more = false;
            }

            if (!more)
                return;
        }
    }

    /// <summary>
    /// Generates the rule's next due occurrence. Returns true when another occurrence is already due.
    /// </summary>
    private async Task<bool> GenerateNextOccurrenceAsync(long ruleId, DateTimeOffset now)
    {
        var rule = (await _ruleRepository.FindAsync(rt => rt.Id == ruleId)).FirstOrDefault();
        if (rule is not { Status: RecurringTransactionStatus.Active, NextExecutionDate: not null }
            || rule.NextExecutionDate.Value > now)
            return false;

        var scheduled = rule.NextExecutionDate.Value;
        var schedule = BuildSchedule(rule);

        if (schedule.FirstOnOrAfter(scheduled) == null)
        {
            // Past the end date (e.g. the end date was moved earlier).
            CompleteRule(rule);
            await _ruleRepository.UpdateAsync(rule);
            return false;
        }

        if (!await _executionRepository.ExistsForOccurrenceAsync(rule.Id, scheduled))
        {
            var execution = new RecurringTransactionExecution
            {
                RecurringTransactionId = rule.Id,
                ScheduledDate = scheduled,
                Status = ExecutionStatus.Pending
            };

            if (!rule.RequiresApproval)
            {
                var transaction = await CreateTransactionForOccurrenceAsync(rule, scheduled, rule.Amount, null);
                execution.Status = ExecutionStatus.Executed;
                execution.TransactionId = transaction.Id;
                execution.ExecutedDate = UtcNow;
                execution.ExecutedAmount = rule.Amount;
                RecordExecuted(rule, scheduled);
            }

            await _executionRepository.AddAsync(execution);
        }

        var next = schedule.NextAfter(scheduled);
        rule.NextExecutionDate = next;
        if (next == null)
            CompleteRule(rule);
        await _ruleRepository.UpdateAsync(rule);

        return next != null && next.Value <= now;
    }

    private async Task RecordFailedOccurrenceAsync(long ruleId, string reason)
    {
        await _executionRepository.ExecuteInTransactionAsync(async () =>
        {
            var rule = (await _ruleRepository.FindAsync(rt => rt.Id == ruleId)).FirstOrDefault();
            if (rule?.NextExecutionDate == null)
                return false;

            var scheduled = rule.NextExecutionDate.Value;
            if (!await _executionRepository.ExistsForOccurrenceAsync(rule.Id, scheduled))
            {
                await _executionRepository.AddAsync(new RecurringTransactionExecution
                {
                    RecurringTransactionId = rule.Id,
                    ScheduledDate = scheduled,
                    Status = ExecutionStatus.Failed,
                    StatusReason = Truncate(reason, 500)
                });
            }

            var next = BuildSchedule(rule).NextAfter(scheduled);
            rule.NextExecutionDate = next;
            if (next == null)
                CompleteRule(rule);
            await _ruleRepository.UpdateAsync(rule);
            return true;
        });

        _logger.LogWarning("Recurring transaction {RuleId} occurrence failed: {Reason}", ruleId, reason);
    }

    /// <summary>
    /// Active rules without a next date (e.g. created by older code) get one, from today onwards.
    /// </summary>
    private async Task RepairMissingNextDatesAsync()
    {
        var rules = await _ruleRepository.FindAsync(rt =>
            rt.Status == RecurringTransactionStatus.Active && rt.NextExecutionDate == null);

        foreach (var rule in rules)
        {
            var schedule = BuildSchedule(rule);
            var from = StartOfToday(schedule.TimeZone);
            if (rule.StartDate > from)
                from = rule.StartDate;

            rule.NextExecutionDate = schedule.FirstOnOrAfter(from);
            if (rule.NextExecutionDate == null)
                CompleteRule(rule);
            await _ruleRepository.UpdateAsync(rule);
        }
    }

    private async Task<Transaction> CreateTransactionForOccurrenceAsync(
        RecurringTransaction rule, DateTimeOffset scheduled, decimal amount, string? approvalNotes)
    {
        var notes = string.IsNullOrWhiteSpace(approvalNotes) ? rule.Notes : approvalNotes;
        var dto = new CreateTransactionDto
        {
            Description = Truncate(rule.Name, MaxTransactionDescriptionLength),
            Amount = amount,
            Currency = rule.Currency,
            Type = rule.Type,
            CategoryId = rule.CategoryId,
            AccountId = rule.AccountId,
            Date = scheduled.ToUniversalTime(),
            IsFromRecurring = true,
            RecurringTransactionId = rule.Id,
            Notes = string.IsNullOrWhiteSpace(notes) ? null : Truncate(notes, MaxTransactionNotesLength)
        };

        // Same path as a manually entered transaction, so the account balance is updated the same way.
        return await _transactionService.CreateTransactionAsync(dto, rule.UserId);
    }

    private static void RecordExecuted(RecurringTransaction rule, DateTimeOffset scheduled)
    {
        rule.ExecutionCount++;
        if (rule.LastExecutedDate == null || rule.LastExecutedDate.Value < scheduled)
            rule.LastExecutedDate = scheduled;
    }

    private static void CompleteRule(RecurringTransaction rule)
    {
        rule.NextExecutionDate = null;
        rule.Status = RecurringTransactionStatus.Completed;
    }

    #endregion

    #region Helpers

    private async Task ValidateOwnershipAsync(TransactionType type, int categoryId, int accountId, Guid userId)
    {
        if (type is not (TransactionType.Expense or TransactionType.Income))
            throw new ValidationException("Recurring transactions must be an expense or income.");

        var account = await _accountService.GetAccountByIdAsync(accountId, userId);
        if (account == null)
            throw new ValidationException($"Account with ID {accountId} does not exist or does not belong to the user.");

        var category = await _categoryRepository.GetByIdAsync(categoryId);
        if (category == null || (category.UserId.HasValue && category.UserId.Value != userId))
            throw new ValidationException($"Category with ID {categoryId} does not exist or does not belong to the user.");

        if (category.Type != type)
            throw new ValidationException("The category does not match the transaction type.");
    }

    private static TimeZoneInfo? ResolveTimeZone(string? timeZoneId)
    {
        if (string.IsNullOrWhiteSpace(timeZoneId))
            return null;
        return RecurrenceSchedule.TryFindTimeZone(timeZoneId)
            ?? throw new ValidationException($"Unknown time zone '{timeZoneId}'.");
    }

    private TimeZoneInfo ResolveStoredTimeZone(RecurringTransaction rule)
    {
        var timeZone = RecurrenceSchedule.TryFindTimeZone(rule.TimeZoneId);
        if (timeZone == null)
            _logger.LogWarning("Recurring transaction {Id} has unknown time zone {TimeZoneId}; using UTC", rule.Id, rule.TimeZoneId);
        return timeZone ?? TimeZoneInfo.Utc;
    }

    private RecurrenceSchedule BuildSchedule(RecurringTransaction rule)
        => new(rule.StartDate, rule.EndDate, rule.Pattern, Math.Max(1, rule.RecurrenceInterval), ResolveStoredTimeZone(rule));

    private DateTimeOffset StartOfToday(TimeZoneInfo timeZone)
        => RecurrenceSchedule.StartOfLocalDay(RecurrenceSchedule.ToLocalDate(UtcNow, timeZone), timeZone);

    /// <summary>End dates are whole local days: the rule may still run on that day.</summary>
    private static DateTimeOffset? NormalizeEndDate(DateTimeOffset? endDate, TimeZoneInfo timeZone)
        => endDate.HasValue
            ? RecurrenceSchedule.StartOfLocalDay(RecurrenceSchedule.ToLocalDate(endDate.Value, timeZone), timeZone)
            : null;

    private static string DescriptionOrName(string? description, string name)
        => string.IsNullOrWhiteSpace(description) ? name.Trim() : description.Trim();

    private static string Truncate(string value, int maxLength)
        => value.Length <= maxLength ? value : value[..maxLength];

    private async Task<RecurringTransactionDto> MapRuleAsync(long id, Guid userId)
    {
        var rule = await _ruleRepository.GetByIdForUserAsync(id, userId)
            ?? throw new EntityNotFoundException($"Recurring transaction with ID {id} not found.");
        return rule.ToDto();
    }

    private async Task<RecurringTransactionExecutionDto> MapExecutionAsync(long executionId, Guid userId)
    {
        var execution = await _executionRepository.GetByIdForUserAsync(executionId, userId)
            ?? throw new EntityNotFoundException($"Execution with ID {executionId} not found.");
        return execution.ToDto();
    }

    #endregion
}
