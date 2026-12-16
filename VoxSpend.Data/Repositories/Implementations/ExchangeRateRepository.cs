using Microsoft.EntityFrameworkCore;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Interfaces.Repositories;

namespace VoxSpend.Data.Repositories.Implementations
{
    public class ExchangeRateRepository : Repository<ExchangeRate>, IExchangeRateRepository
    {
        public ExchangeRateRepository(AppDbContext dbContext) : base(dbContext)
        {
        }

        public Task<ExchangeRate?> GetLatestActiveRateAsync(string fromCurrency, string toCurrency)
        {
            var from = fromCurrency.ToUpperInvariant();
            var to = toCurrency.ToUpperInvariant();

            return _dbSet
                .AsNoTracking()
                .Where(r => r.IsActive && r.FromCurrency == from && r.ToCurrency == to)
                .OrderByDescending(r => r.FetchedAt)
                .FirstOrDefaultAsync();
        }

        public Task<DateTimeOffset?> GetLatestActiveFetchedAtAsync()
        {
            return _dbSet
                .AsNoTracking()
                .Where(r => r.IsActive)
                .OrderByDescending(r => r.FetchedAt)
                .Select(r => (DateTimeOffset?)r.FetchedAt)
                .FirstOrDefaultAsync();
        }

        public async Task ReplaceActiveRatesAsync(IReadOnlyCollection<ExchangeRate> newRates, DateTimeOffset timestamp)
        {
            ArgumentNullException.ThrowIfNull(newRates);

            await ExecuteInTransactionAsync(async () =>
            {
                if (_dbContext.Database.IsRelational())
                {
                    await _dbSet
                        .Where(r => r.IsActive)
                        .ExecuteUpdateAsync(s => s
                            .SetProperty(r => r.IsActive, false)
                            .SetProperty(r => r.UpdatedAt, timestamp));
                }
                else
                {
                    var activeRates = await _dbSet.Where(r => r.IsActive).ToListAsync();
                    foreach (var oldRate in activeRates)
                    {
                        oldRate.IsActive = false;
                        oldRate.UpdatedAt = timestamp;
                    }
                }

                if (newRates.Count > 0)
                {
                    await _dbSet.AddRangeAsync(newRates);
                }

                await _dbContext.SaveChangesAsync();
                return true;
            });
        }
    }
}
