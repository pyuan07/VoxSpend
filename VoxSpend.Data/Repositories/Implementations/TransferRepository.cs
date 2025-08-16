using Microsoft.EntityFrameworkCore;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Repositories.Interfaces;

namespace VoxSpend.Data.Repositories.Implementations
{
    /// <summary>
    /// Repository implementation for transfer operations
    /// </summary>
    public class TransferRepository : Repository<TransferRecord>, ITransferRepository
    {
        public TransferRepository(AppDbContext dbContext) : base(dbContext)
        {
        }

        public async Task<IReadOnlyList<TransferRecord>> GetUserTransferHistoryAsync(Guid userId, int page = 1, int pageSize = 50)
        {
            return await _dbSet
                .Where(t => t.UserId == userId)
                .Include(t => t.FromAccount)
                .Include(t => t.ToAccount)
                .OrderByDescending(t => t.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
        }

        public async Task<IReadOnlyList<TransferRecord>> GetAccountTransferHistoryAsync(Guid userId, int accountId)
        {
            return await _dbSet
                .Where(t => t.UserId == userId && (t.FromAccountId == accountId || t.ToAccountId == accountId))
                .Include(t => t.FromAccount)
                .Include(t => t.ToAccount)
                .OrderByDescending(t => t.CreatedAt)
                .ToListAsync();
        }

        public async Task<Dictionary<string, object>> GetTransferStatsAsync(Guid userId, DateTime? startDate = null, DateTime? endDate = null)
        {
            var query = _dbSet.Where(t => t.UserId == userId);

            if (startDate.HasValue)
                query = query.Where(t => t.CreatedAt >= startDate.Value);

            if (endDate.HasValue)
                query = query.Where(t => t.CreatedAt <= endDate.Value);

            var transfers = await query.ToListAsync();

            return new Dictionary<string, object>
            {
                ["TotalTransfers"] = transfers.Count,
                ["TotalTransactionsMoved"] = transfers.Sum(t => t.TransactionCount),
                ["CurrencyConversions"] = transfers.Count(t => !t.FromCurrency.Equals(t.ToCurrency, StringComparison.OrdinalIgnoreCase)),
                ["TransferTypes"] = transfers.GroupBy(t => t.TransferType)
                    .ToDictionary(g => g.Key, g => g.Count())
            };
        }
    }
}