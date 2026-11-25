using Microsoft.EntityFrameworkCore;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;
using VoxSpend.Data.Interfaces.Repositories;

namespace VoxSpend.Data.Repositories.Implementations;

/// <summary>
/// Repository implementation for RecurringTransactionExecution entity operations
/// </summary>
public class RecurringTransactionExecutionRepository : Repository<RecurringTransactionExecution>, IRecurringTransactionExecutionRepository
{
    public RecurringTransactionExecutionRepository(AppDbContext dbContext) : base(dbContext)
    {
    }

    public async Task<RecurringTransactionExecution?> GetByIdForUserAsync(long executionId, Guid userId)
    {
        return await _dbSet
            .Include(e => e.RecurringTransaction)
                .ThenInclude(rt => rt.Category)
            .Include(e => e.RecurringTransaction)
                .ThenInclude(rt => rt.Account)
            .FirstOrDefaultAsync(e => e.Id == executionId && e.RecurringTransaction.UserId == userId);
    }

    public async Task<bool> ExistsForOccurrenceAsync(long recurringTransactionId, DateTimeOffset scheduledDate)
    {
        return await _dbSet.AnyAsync(e =>
            e.RecurringTransactionId == recurringTransactionId && e.ScheduledDate == scheduledDate);
    }

    public async Task<bool> TryTransitionStatusAsync(long executionId, ExecutionStatus from, ExecutionStatus to)
    {
        var now = DateTimeOffset.UtcNow;

        if (_dbContext.Database.IsRelational())
        {
            // A conditional UPDATE takes the row lock, so of two concurrent callers only one sees 1 row affected.
            var affected = await _dbSet
                .Where(e => e.Id == executionId && e.Status == from)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(e => e.Status, to)
                    .SetProperty(e => e.UpdatedAt, now));
            return affected == 1;
        }

        // Providers without ExecuteUpdate (the in-memory test provider): check-then-set.
        var execution = await _dbSet.FirstOrDefaultAsync(e => e.Id == executionId);
        if (execution == null || execution.Status != from)
            return false;
        execution.Status = to;
        execution.UpdatedAt = now;
        await _dbContext.SaveChangesAsync();
        return true;
    }

    public new async Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> operation)
    {
        var strategy = _dbContext.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _dbContext.Database.BeginTransactionAsync();
            try
            {
                var result = await operation();
                await transaction.CommitAsync();
                return result;
            }
            catch
            {
                await transaction.RollbackAsync();
                _dbContext.ChangeTracker.Clear();
                throw;
            }
        });
    }

    public async Task<IEnumerable<RecurringTransactionExecution>> GetPendingExecutionsAsync(Guid userId)
    {
        return await _dbSet
            .Include(e => e.RecurringTransaction)
                .ThenInclude(rt => rt.Category)
            .Include(e => e.RecurringTransaction)
                .ThenInclude(rt => rt.Account)
            .Where(e => e.RecurringTransaction.UserId == userId &&
                       (e.Status == ExecutionStatus.Pending || e.Status == ExecutionStatus.Approved))
            .OrderBy(e => e.ScheduledDate)
            .ToListAsync();
    }

    public async Task<IEnumerable<RecurringTransactionExecution>> GetByRecurringTransactionIdAsync(long recurringTransactionId)
    {
        return await _dbSet
            .Include(e => e.Transaction)
            .Where(e => e.RecurringTransactionId == recurringTransactionId)
            .OrderByDescending(e => e.ScheduledDate)
            .ToListAsync();
    }

    public async Task<IEnumerable<RecurringTransactionExecution>> GetByStatusAndDateRangeAsync(ExecutionStatus status, DateTimeOffset? startDate = null, DateTimeOffset? endDate = null)
    {
        var query = _dbSet
            .Include(e => e.RecurringTransaction)
            .Where(e => e.Status == status);

        if (startDate.HasValue)
        {
            query = query.Where(e => e.ScheduledDate >= startDate.Value);
        }

        if (endDate.HasValue)
        {
            query = query.Where(e => e.ScheduledDate <= endDate.Value);
        }

        return await query
            .OrderBy(e => e.ScheduledDate)
            .ToListAsync();
    }

    public async Task<IEnumerable<RecurringTransactionExecution>> GetUpcomingExecutionsAsync(int daysAhead = 30, Guid? userId = null)
    {
        var cutoffDate = DateTimeOffset.UtcNow.AddDays(daysAhead);
        var query = _dbSet
            .Include(e => e.RecurringTransaction)
                .ThenInclude(rt => rt.Category)
            .Include(e => e.RecurringTransaction)
                .ThenInclude(rt => rt.Account)
            .Where(e => (e.Status == ExecutionStatus.Pending || e.Status == ExecutionStatus.Approved) &&
                       e.ScheduledDate <= cutoffDate);

        if (userId.HasValue)
        {
            query = query.Where(e => e.RecurringTransaction.UserId == userId.Value);
        }

        return await query
            .OrderBy(e => e.ScheduledDate)
            .ToListAsync();
    }

    public async Task UpdateExecutionStatusAsync(long executionId, ExecutionStatus status, string? statusReason = null)
    {
        var execution = await _dbSet.FindAsync(executionId);
        if (execution != null)
        {
            execution.Status = status;
            execution.StatusReason = statusReason;
            execution.UpdatedAt = DateTimeOffset.UtcNow;

            if (status == ExecutionStatus.Executed)
            {
                execution.ExecutedDate = DateTimeOffset.UtcNow;
            }

            await _dbContext.SaveChangesAsync();
        }
    }

    public async Task LinkToTransactionAsync(long executionId, long transactionId, decimal executedAmount)
    {
        var execution = await _dbSet.FindAsync(executionId);
        if (execution != null)
        {
            execution.TransactionId = transactionId;
            execution.ExecutedAmount = executedAmount;
            execution.Status = ExecutionStatus.Executed;
            execution.ExecutedDate = DateTimeOffset.UtcNow;
            execution.UpdatedAt = DateTimeOffset.UtcNow;
            await _dbContext.SaveChangesAsync();
        }
    }

    public async Task<IEnumerable<RecurringTransactionExecution>> GetExecutionHistoryAsync(long recurringTransactionId, int skip = 0, int take = 50)
    {
        return await _dbSet
            .Include(e => e.Transaction)
            .Where(e => e.RecurringTransactionId == recurringTransactionId)
            .OrderByDescending(e => e.ScheduledDate)
            .Skip(skip)
            .Take(take)
            .ToListAsync();
    }

    public async Task<IEnumerable<RecurringTransactionExecution>> GetFailedExecutionsForRetryAsync(int maxRetryCount = 3)
    {
        var cutoffDate = DateTimeOffset.UtcNow.AddHours(-1); // Only retry failures older than 1 hour

        return await _dbSet
            .Include(e => e.RecurringTransaction)
            .Where(e => e.Status == ExecutionStatus.Failed &&
                       e.UpdatedAt <= cutoffDate)
            .OrderBy(e => e.UpdatedAt)
            .Take(maxRetryCount)
            .ToListAsync();
    }

    public async Task<int> CleanupOldExecutionsAsync(DateTimeOffset cutoffDate)
    {
        var executionsToDelete = await _dbSet
            .Where(e => e.Status == ExecutionStatus.Executed &&
                       e.ExecutedDate.HasValue &&
                       e.ExecutedDate.Value < cutoffDate)
            .ToListAsync();

        if (executionsToDelete.Any())
        {
            _dbSet.RemoveRange(executionsToDelete);
            await _dbContext.SaveChangesAsync();
        }

        return executionsToDelete.Count;
    }
}