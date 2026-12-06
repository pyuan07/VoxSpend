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

    public async Task<RecurringTransaction?> GetByIdForUserAsync(long id, Guid userId)
    {
        return await _dbSet
            .Include(rt => rt.Category)
            .Include(rt => rt.Account)
            .FirstOrDefaultAsync(rt => rt.Id == id && rt.UserId == userId);
    }
}