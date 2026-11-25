using Microsoft.EntityFrameworkCore;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;
using VoxSpend.Data.Interfaces.Repositories;

namespace VoxSpend.Data.Repositories.Implementations;

/// <summary>
/// Repository implementation for RecurringTransaction entity operations
/// </summary>
public class RecurringTransactionRepository : Repository<RecurringTransaction>, IRecurringTransactionRepository
{
    public RecurringTransactionRepository(AppDbContext dbContext) : base(dbContext)
    {
    }

    public override async Task<RecurringTransaction?> GetByIdAsync(object id)
    {
        return await _dbSet
            .Include(rt => rt.Category)
            .Include(rt => rt.Account)
            .FirstOrDefaultAsync(rt => rt.Id.Equals(id));
    }

    public async Task<IEnumerable<RecurringTransaction>> GetUserRecurringTransactionsAsync(Guid userId, RecurringTransactionStatus? status = null, int skip = 0, int take = 50)
    {
        var query = _dbSet
            .Include(rt => rt.Category)
            .Include(rt => rt.Account)
            .Where(rt => rt.UserId == userId);

        if (status.HasValue)
        {
            query = query.Where(rt => rt.Status == status.Value);
        }

        return await query
            .OrderByDescending(rt => rt.CreatedAt)
            .Skip(skip)
            .Take(take)
            .ToListAsync();
    }

    public async Task<IEnumerable<RecurringTransaction>> GetDueRecurringTransactionsAsync(DateTimeOffset currentDate)
    {
        return await _dbSet
            .Include(rt => rt.Category)
            .Include(rt => rt.Account)
            .Where(rt => rt.Status == RecurringTransactionStatus.Active &&
                        rt.NextExecutionDate.HasValue &&
                        rt.NextExecutionDate.Value <= currentDate)
            .ToListAsync();
    }

    public async Task<IEnumerable<RecurringTransaction>> GetActiveRecurringTransactionsDueForExecutionAsync(DateTimeOffset currentDate)
    {
        // Not tracked: the generator reloads each rule inside its own transaction, and a tracked
        // copy from here would hide changes another instance or the user made in the meantime.
        return await _dbSet
            .AsNoTracking()
            .Where(rt => rt.Status == RecurringTransactionStatus.Active &&
                        rt.NextExecutionDate.HasValue &&
                        rt.NextExecutionDate.Value <= currentDate)
            .ToListAsync();
    }

    public async Task<IEnumerable<RecurringTransaction>> GetRecurringTransactionsNeedingNotificationAsync(DateTimeOffset currentDate)
    {
        return await _dbSet
            .Include(rt => rt.Category)
            .Include(rt => rt.Account)
            .Where(rt => rt.Status == RecurringTransactionStatus.Active &&
                        rt.RequiresApproval &&
                        rt.NextExecutionDate.HasValue &&
                        rt.NextExecutionDate.Value <= currentDate.AddDays(rt.DaysBeforeNotification) &&
                        rt.NextExecutionDate.Value > currentDate)
            .ToListAsync();
    }

    public async Task UpdateNextExecutionDateAsync(long recurringTransactionId, DateTimeOffset nextDate)
    {
        var recurringTransaction = await _dbSet.FindAsync(recurringTransactionId);
        if (recurringTransaction != null)
        {
            recurringTransaction.NextExecutionDate = nextDate;
            recurringTransaction.UpdatedAt = DateTimeOffset.UtcNow;
            await _dbContext.SaveChangesAsync();
        }
    }

    public async Task UpdateExecutionCountAsync(long recurringTransactionId, DateTimeOffset lastExecutedDate)
    {
        var recurringTransaction = await _dbSet.FindAsync(recurringTransactionId);
        if (recurringTransaction != null)
        {
            recurringTransaction.ExecutionCount++;
            recurringTransaction.LastExecutedDate = lastExecutedDate;
            recurringTransaction.UpdatedAt = DateTimeOffset.UtcNow;

            await _dbContext.SaveChangesAsync();
        }
    }

    public async Task<IEnumerable<RecurringTransaction>> GetByCategoryAsync(int categoryId, Guid userId)
    {
        return await _dbSet
            .Include(rt => rt.Category)
            .Include(rt => rt.Account)
            .Where(rt => rt.CategoryId == categoryId && rt.UserId == userId)
            .OrderByDescending(rt => rt.CreatedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<RecurringTransaction>> GetByAccountAsync(int accountId, Guid userId)
    {
        return await _dbSet
            .Include(rt => rt.Category)
            .Include(rt => rt.Account)
            .Where(rt => rt.AccountId == accountId && rt.UserId == userId)
            .OrderByDescending(rt => rt.CreatedAt)
            .ToListAsync();
    }

    public async Task<RecurringTransaction?> GetByIdForUserAsync(long id, Guid userId)
    {
        return await _dbSet
            .Include(rt => rt.Category)
            .Include(rt => rt.Account)
            .FirstOrDefaultAsync(rt => rt.Id == id && rt.UserId == userId);
    }

    public async Task<int> GetActiveCountAsync(Guid userId)
    {
        return await _dbSet
            .CountAsync(rt => rt.UserId == userId && rt.Status == RecurringTransactionStatus.Active);
    }
}