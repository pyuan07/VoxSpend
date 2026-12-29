using VoxSpend.Data.Entities;
using Microsoft.EntityFrameworkCore;
using VoxSpend.Data.Interfaces.Repositories;

namespace VoxSpend.Data.Repositories.Implementations
{
    public class UserRepository : Repository<User>, IUserRepository
    {
        public UserRepository(AppDbContext dbContext) : base(dbContext)
        {
        }

        public Task<int> DeleteWithDataAsync(string emailSuffix, DateTimeOffset createdBefore) =>
            ExecuteInTransactionAsync(async () =>
            {
                var ids = await _dbSet
                    .Where(u => u.Email.EndsWith(emailSuffix) && u.CreatedAt < createdBefore)
                    .Select(u => u.Id)
                    .ToListAsync();
                if (ids.Count == 0) return 0;

                // Accounts and categories can't go while these still point at them; the rest cascades from the user
                await _dbContext.RecurringTransactions.Where(r => ids.Contains(r.UserId)).ExecuteDeleteAsync();
                await _dbContext.Transactions.Where(t => ids.Contains(t.UserId)).ExecuteDeleteAsync();
                return await _dbSet.Where(u => ids.Contains(u.Id)).ExecuteDeleteAsync();
            });
    }
}
