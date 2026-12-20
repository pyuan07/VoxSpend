using Microsoft.EntityFrameworkCore;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Interfaces.Repositories;

namespace VoxSpend.Data.Repositories.Implementations
{
    public class AiDailyUsageRepository : IAiDailyUsageRepository
    {
        private readonly AppDbContext _dbContext;

        public AiDailyUsageRepository(AppDbContext dbContext)
        {
            _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        }

        public async Task<bool> TryIncrementAsync(Guid userId, DateOnly day, int limit)
        {
            if (limit <= 0)
                return false;
            if (!_dbContext.Database.IsRelational())
                return await TryIncrementInMemoryAsync(userId, day, limit);

            // Only today's row is ever read: drop the user's older ones so the table stays one row per active user
            await _dbContext.AiDailyUsages
                .Where(u => u.UserId == userId && u.UsageDate < day)
                .ExecuteDeleteAsync();

            // Insert-or-increment in one statement; the WHERE makes it a no-op (0 rows) at the limit
            var changed = await _dbContext.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO "AiDailyUsages" ("UserId", "UsageDate", "Count")
                VALUES ({userId}, {day}, 1)
                ON CONFLICT ("UserId", "UsageDate")
                DO UPDATE SET "Count" = "AiDailyUsages"."Count" + 1
                WHERE "AiDailyUsages"."Count" < {limit}
                """);
            return changed == 1;
        }

        public async Task DecrementAsync(Guid userId, DateOnly day)
        {
            if (!_dbContext.Database.IsRelational())
            {
                var row = await _dbContext.AiDailyUsages.FindAsync(userId, day);
                if (row is { Count: > 0 })
                {
                    row.Count--;
                    await _dbContext.SaveChangesAsync();
                }
                return;
            }

            await _dbContext.AiDailyUsages
                .Where(u => u.UserId == userId && u.UsageDate == day && u.Count > 0)
                .ExecuteUpdateAsync(s => s.SetProperty(u => u.Count, u => u.Count - 1));
        }

        public async Task<int> GetCountAsync(Guid userId, DateOnly day) =>
            await _dbContext.AiDailyUsages
                .AsNoTracking()
                .Where(u => u.UserId == userId && u.UsageDate == day)
                .Select(u => u.Count)
                .FirstOrDefaultAsync();

        /// <summary>The EF InMemory provider (unit tests) has no SQL; same result, without the concurrency guarantee.</summary>
        private async Task<bool> TryIncrementInMemoryAsync(Guid userId, DateOnly day, int limit)
        {
            var row = await _dbContext.AiDailyUsages.FindAsync(userId, day);
            if (row == null)
            {
                _dbContext.AiDailyUsages.Add(new AiDailyUsage { UserId = userId, UsageDate = day, Count = 1 });
            }
            else if (row.Count < limit)
            {
                row.Count++;
            }
            else
            {
                return false;
            }

            await _dbContext.SaveChangesAsync();
            return true;
        }
    }
}
