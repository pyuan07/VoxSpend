using AutoMapper;
using Microsoft.Extensions.Logging;
using VoxSpend.Core.Dtos;
using VoxSpend.Core.DTOs;
using VoxSpend.Core.Exceptions;
using VoxSpend.Core.Interfaces;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;
using VoxSpend.Data.Interfaces.Repositories;

namespace VoxSpend.Core.Services;

/// <summary>
/// Service implementation for managing recurring transactions
/// </summary>
public class RecurringTransactionService : IRecurringTransactionService
{
    private readonly IRecurringTransactionRepository _recurringTransactionRepository;
    private readonly IRecurringTransactionExecutionRepository _executionRepository;
    private readonly ITransactionService _transactionService;
    private readonly IMapper _mapper;
    private readonly ILogger<RecurringTransactionService> _logger;

    public RecurringTransactionService(
        IRecurringTransactionRepository recurringTransactionRepository,
        IRecurringTransactionExecutionRepository executionRepository,
        ITransactionService transactionService,
        IMapper mapper,
        ILogger<RecurringTransactionService> logger)
    {
        _recurringTransactionRepository = recurringTransactionRepository ?? throw new ArgumentNullException(nameof(recurringTransactionRepository));
        _executionRepository = executionRepository ?? throw new ArgumentNullException(nameof(executionRepository));
        _transactionService = transactionService ?? throw new ArgumentNullException(nameof(transactionService));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<RecurringTransactionDto?> GetRecurringTransactionByIdAsync(long id, Guid userId)
    {
        _logger.LogInformation("Getting recurring transaction {Id} for user {UserId}", id, userId);

        var recurringTransaction = await _recurringTransactionRepository.GetByIdAsync(id);
        if (recurringTransaction == null || recurringTransaction.UserId != userId)
        {
            return null;
        }

        return _mapper.Map<RecurringTransactionDto>(recurringTransaction);
    }

    public async Task<PagedResult<RecurringTransactionDto>> GetUserRecurringTransactionsAsync(Guid userId, RecurringTransactionFilterDto filter)
    {
        _logger.LogInformation("Getting recurring transactions for user {UserId} with filter", userId);

        var skip = (filter.PageNumber - 1) * filter.PageSize;
        var recurringTransactions = await _recurringTransactionRepository.GetUserRecurringTransactionsAsync(
            userId, filter.Status, skip, filter.PageSize);

        var totalCount = await _recurringTransactionRepository.CountAsync(rt => rt.UserId == userId);
        var dtos = _mapper.Map<IEnumerable<RecurringTransactionDto>>(recurringTransactions);

        return new PagedResult<RecurringTransactionDto>
        {
            Items = dtos,
            Pagination = new PaginationMetadata
            {
                TotalCount = totalCount,
                Page = filter.PageNumber,
                PageSize = filter.PageSize,
                TotalPages = (int)Math.Ceiling(totalCount / (double)filter.PageSize)
            }
        };
    }

    public async Task<RecurringTransactionDto> CreateRecurringTransactionAsync(CreateRecurringTransactionDto createDto, Guid userId)
    {
        _logger.LogInformation("Creating recurring transaction for user {UserId}", userId);

        // Validate business rules
        await ValidateCreateRecurringTransactionAsync(createDto, userId);

        var recurringTransaction = _mapper.Map<RecurringTransaction>(createDto);
        recurringTransaction.UserId = userId;

        // Calculate the first execution date
        recurringTransaction.NextExecutionDate = CalculateNextExecutionDate(recurringTransaction.StartDate, recurringTransaction);

        var createdEntity = await _recurringTransactionRepository.AddAsync(recurringTransaction);
        return _mapper.Map<RecurringTransactionDto>(createdEntity);
    }

    public async Task<RecurringTransactionDto> UpdateRecurringTransactionAsync(long id, UpdateRecurringTransactionDto updateDto, Guid userId)
    {
        _logger.LogInformation("Updating recurring transaction {Id} for user {UserId}", id, userId);

        var existingTransaction = await _recurringTransactionRepository.GetByIdAsync(id);
        if (existingTransaction == null || existingTransaction.UserId != userId)
        {
            throw new EntityNotFoundException($"Recurring transaction with ID {id} not found.");
        }

        // Validate business rules for update
        await ValidateUpdateRecurringTransactionAsync(updateDto, existingTransaction);

        _mapper.Map(updateDto, existingTransaction);

        // Recalculate next execution date if pattern changed
        if (ShouldRecalculateNextExecution(existingTransaction, updateDto))
        {
            existingTransaction.NextExecutionDate = CalculateNextExecutionDate(
                existingTransaction.LastExecutedDate ?? existingTransaction.StartDate, 
                existingTransaction);
        }

        await _recurringTransactionRepository.UpdateAsync(existingTransaction);
        return _mapper.Map<RecurringTransactionDto>(existingTransaction);
    }

    public async Task<bool> DeleteRecurringTransactionAsync(long id, Guid userId)
    {
        _logger.LogInformation("Deleting recurring transaction {Id} for user {UserId}", id, userId);

        var recurringTransaction = await _recurringTransactionRepository.GetByIdAsync(id);
        if (recurringTransaction == null || recurringTransaction.UserId != userId)
        {
            return false;
        }

        // Cancel all pending executions
        var pendingExecutions = await _executionRepository.GetByRecurringTransactionIdAsync(id);
        var pendingList = pendingExecutions.Where(e => e.Status == ExecutionStatus.Pending || e.Status == ExecutionStatus.Approved);

        foreach (var execution in pendingList)
        {
            await _executionRepository.UpdateExecutionStatusAsync(execution.Id, ExecutionStatus.Cancelled, "Recurring transaction deleted");
        }

        await _recurringTransactionRepository.DeleteAsync(recurringTransaction);
        return true;
    }

    public async Task<RecurringTransactionDto> PauseRecurringTransactionAsync(long id, Guid userId)
    {
        _logger.LogInformation("Pausing recurring transaction {Id} for user {UserId}", id, userId);

        var recurringTransaction = await _recurringTransactionRepository.GetByIdAsync(id);
        if (recurringTransaction == null || recurringTransaction.UserId != userId)
        {
            throw new EntityNotFoundException($"Recurring transaction with ID {id} not found.");
        }

        recurringTransaction.Status = RecurringTransactionStatus.Paused;
        await _recurringTransactionRepository.UpdateAsync(recurringTransaction);

        return _mapper.Map<RecurringTransactionDto>(recurringTransaction);
    }

    public async Task<RecurringTransactionDto> ResumeRecurringTransactionAsync(long id, Guid userId)
    {
        _logger.LogInformation("Resuming recurring transaction {Id} for user {UserId}", id, userId);

        var recurringTransaction = await _recurringTransactionRepository.GetByIdAsync(id);
        if (recurringTransaction == null || recurringTransaction.UserId != userId)
        {
            throw new EntityNotFoundException($"Recurring transaction with ID {id} not found.");
        }

        recurringTransaction.Status = RecurringTransactionStatus.Active;
        
        // Recalculate next execution date
        recurringTransaction.NextExecutionDate = CalculateNextExecutionDate(
            recurringTransaction.LastExecutedDate ?? recurringTransaction.StartDate, 
            recurringTransaction);

        await _recurringTransactionRepository.UpdateAsync(recurringTransaction);

        return _mapper.Map<RecurringTransactionDto>(recurringTransaction);
    }

    public async Task<IEnumerable<RecurringTransactionExecutionDto>> GetPendingExecutionsAsync(Guid userId)
    {
        _logger.LogInformation("Getting pending executions for user {UserId}", userId);

        var pendingExecutions = await _executionRepository.GetPendingExecutionsAsync(userId);
        return _mapper.Map<IEnumerable<RecurringTransactionExecutionDto>>(pendingExecutions);
    }

    public async Task<PagedResult<RecurringTransactionExecutionDto>> GetExecutionHistoryAsync(long recurringTransactionId, Guid userId, int pageNumber = 1, int pageSize = 50)
    {
        _logger.LogInformation("Getting execution history for recurring transaction {Id} for user {UserId}", recurringTransactionId, userId);

        // Validate access
        var recurringTransaction = await _recurringTransactionRepository.GetByIdAsync(recurringTransactionId);
        if (recurringTransaction == null || recurringTransaction.UserId != userId)
        {
            throw new EntityNotFoundException($"Recurring transaction with ID {recurringTransactionId} not found.");
        }

        var skip = (pageNumber - 1) * pageSize;
        var executions = await _executionRepository.GetExecutionHistoryAsync(recurringTransactionId, skip, pageSize);
        var totalCount = await _executionRepository.CountAsync(e => e.RecurringTransactionId == recurringTransactionId);

        var dtos = _mapper.Map<IEnumerable<RecurringTransactionExecutionDto>>(executions);

        return new PagedResult<RecurringTransactionExecutionDto>
        {
            Items = dtos,
            Pagination = new PaginationMetadata
            {
                TotalCount = totalCount,
                Page = pageNumber,
                PageSize = pageSize,
                TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize)
            }
        };
    }

    // This method is getting quite long, I'll continue in the next part...
    private async Task ValidateCreateRecurringTransactionAsync(CreateRecurringTransactionDto createDto, Guid userId)
    {
        // Add additional validation logic here as needed
        await Task.CompletedTask;
    }

    private async Task ValidateUpdateRecurringTransactionAsync(UpdateRecurringTransactionDto updateDto, RecurringTransaction existingTransaction)
    {
        // Add additional validation logic here as needed
        await Task.CompletedTask;
    }

    private bool ShouldRecalculateNextExecution(RecurringTransaction existing, UpdateRecurringTransactionDto updateDto)
    {
        return existing.Pattern != updateDto.Pattern || 
               existing.RecurrenceInterval != updateDto.RecurrenceInterval;
    }

    private DateTimeOffset? CalculateNextExecutionDate(DateTimeOffset fromDate, RecurringTransaction recurringTransaction)
    {
        var nextDate = fromDate;

        switch (recurringTransaction.Pattern)
        {
            case RecurrencePattern.Monthly:
                nextDate = fromDate.AddMonths(recurringTransaction.RecurrenceInterval);
                break;
            case RecurrencePattern.Quarterly:
                nextDate = fromDate.AddMonths(3 * recurringTransaction.RecurrenceInterval);
                break;
            case RecurrencePattern.SemiAnnually:
                nextDate = fromDate.AddMonths(6 * recurringTransaction.RecurrenceInterval);
                break;
            case RecurrencePattern.Annually:
                nextDate = fromDate.AddMonths(12 * recurringTransaction.RecurrenceInterval);
                break;
            case RecurrencePattern.Custom:
                nextDate = fromDate.AddMonths(recurringTransaction.RecurrenceInterval);
                break;
        }

        // Check if the next execution date exceeds the end date (if specified)
        if (recurringTransaction.EndDate.HasValue && nextDate > recurringTransaction.EndDate.Value)
        {
            return null; // No more executions - the recurring transaction has ended
        }

        return nextDate;
    }

    // I'll need to implement the remaining methods...
    // For now, let me add placeholder implementations
    public Task<RecurringTransactionExecutionDto> ApproveExecutionAsync(long executionId, ApproveExecutionDto approvalDto, Guid userId)
    {
        throw new NotImplementedException("Will implement in next iteration");
    }

    public Task<RecurringTransactionExecutionDto> RejectExecutionAsync(long executionId, RejectExecutionDto rejectionDto, Guid userId)
    {
        throw new NotImplementedException("Will implement in next iteration");
    }

    public Task<Transaction> ExecuteRecurringTransactionAsync(long executionId, Guid userId)
    {
        throw new NotImplementedException("Will implement in next iteration");
    }

    public async Task ProcessDueRecurringTransactionsAsync()
    {
        _logger.LogInformation("Starting to process due recurring transactions");

        try
        {
            var utcNow = DateTimeOffset.UtcNow;
            
            // Get all active recurring transactions that are due for execution
            var dueTransactions = await _recurringTransactionRepository.GetActiveRecurringTransactionsDueForExecutionAsync(utcNow);
            
            _logger.LogInformation("Found {Count} recurring transactions due for execution", dueTransactions.Count());

            foreach (var transaction in dueTransactions)
            {
                try
                {
                    await ProcessDueTransactionAsync(transaction, utcNow);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to process recurring transaction {TransactionId}", transaction.Id);
                    // Continue processing other transactions even if one fails
                }
            }

            _logger.LogInformation("Completed processing due recurring transactions");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in ProcessDueRecurringTransactionsAsync");
            throw;
        }
    }

    private async Task ProcessDueTransactionAsync(RecurringTransaction transaction, DateTimeOffset executionDate)
    {
        _logger.LogDebug("Processing due recurring transaction {TransactionId} - {TransactionName}", transaction.Id, transaction.Name);

        // Check if transaction is enabled (Status = Active)
        if (transaction.Status != RecurringTransactionStatus.Active)
        {
            _logger.LogDebug("Skipping recurring transaction {TransactionId} - Status is {Status}", transaction.Id, transaction.Status);
            return;
        }

        // Check if we've exceeded the end date
        if (transaction.EndDate.HasValue && executionDate > transaction.EndDate.Value)
        {
            _logger.LogInformation("Recurring transaction {TransactionId} has passed its end date. Marking as completed.", transaction.Id);
            transaction.Status = RecurringTransactionStatus.Completed;
            await _recurringTransactionRepository.UpdateAsync(transaction);
            return;
        }

        if (transaction.RequiresApproval)
        {
            // Create pending execution for approval
            await CreatePendingExecutionAsync(transaction, executionDate);
            _logger.LogDebug("Created pending execution for recurring transaction {TransactionId} requiring approval", transaction.Id);
        }
        else
        {
            // Automatically execute the transaction
            await AutoExecuteRecurringTransactionAsync(transaction, executionDate);
            _logger.LogDebug("Auto-executed recurring transaction {TransactionId}", transaction.Id);
        }

        // Update next execution date
        var nextExecutionDate = CalculateNextExecutionDate(executionDate, transaction);
        transaction.NextExecutionDate = nextExecutionDate;
        transaction.LastExecutedDate = executionDate;

        await _recurringTransactionRepository.UpdateAsync(transaction);
    }

    private async Task CreatePendingExecutionAsync(RecurringTransaction transaction, DateTimeOffset executionDate)
    {
        var execution = new RecurringTransactionExecution
        {
            RecurringTransactionId = transaction.Id,
            ScheduledDate = executionDate,
            Status = ExecutionStatus.Pending,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        await _executionRepository.AddAsync(execution);
    }

    private async Task AutoExecuteRecurringTransactionAsync(RecurringTransaction transaction, DateTimeOffset executionDate)
    {
        // Create execution record first
        var execution = new RecurringTransactionExecution
        {
            RecurringTransactionId = transaction.Id,
            ScheduledDate = executionDate,
            ExecutedDate = DateTimeOffset.UtcNow,
            ExecutedAmount = transaction.Amount,
            Status = ExecutionStatus.Executed,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        await _executionRepository.AddAsync(execution);

        // Create the actual transaction
        var transactionDto = new CreateTransactionDto
        {
            Description = transaction.Description,
            Amount = transaction.Amount,
            Currency = transaction.Currency,
            Type = transaction.Type,
            CategoryId = transaction.CategoryId,
            AccountId = transaction.AccountId,
            Date = executionDate,
            IsFromRecurring = true,
            RecurringTransactionId = transaction.Id,
            Notes = $"Auto-generated from recurring transaction: {transaction.Name}"
        };

        await _transactionService.CreateTransactionAsync(transactionDto, transaction.UserId);

        // Update execution count
        transaction.ExecutionCount++;
    }

    public Task CalculateNextExecutionDatesAsync()
    {
        throw new NotImplementedException("Will implement in next iteration");
    }

    public Task<IEnumerable<RecurringTransactionExecutionDto>> GetUpcomingExecutionsAsync(Guid userId, int daysAhead = 30)
    {
        throw new NotImplementedException("Will implement in next iteration");
    }

    public Task<ExecutionSummaryDto> GetExecutionSummaryAsync(long recurringTransactionId, Guid userId)
    {
        throw new NotImplementedException("Will implement in next iteration");
    }

    public Task<IEnumerable<RecurringTransactionExecutionDto>> BulkApproveExecutionsAsync(List<long> executionIds, Guid userId)
    {
        throw new NotImplementedException("Will implement in next iteration");
    }

    public Task<IEnumerable<RecurringTransactionExecutionDto>> BulkRejectExecutionsAsync(List<long> executionIds, string reason, Guid userId)
    {
        throw new NotImplementedException("Will implement in next iteration");
    }

    public Task<IEnumerable<RecurringTransactionDto>> GetRecurringTransactionsByCategoryAsync(int categoryId, Guid userId)
    {
        throw new NotImplementedException("Will implement in next iteration");
    }

    public Task<IEnumerable<RecurringTransactionDto>> GetRecurringTransactionsByAccountAsync(int accountId, Guid userId)
    {
        throw new NotImplementedException("Will implement in next iteration");
    }

}