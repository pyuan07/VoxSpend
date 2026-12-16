using VoxSpend.Data.Entities;

namespace VoxSpend.Data.Interfaces.Repositories
{
    /// <summary>
    /// Repository for querying and batch-updating exchange rates without full-table scans.
    /// </summary>
    public interface IExchangeRateRepository : IRepository<ExchangeRate>
    {
        /// <summary>
        /// Gets the most recent active rate for a currency pair.
        /// </summary>
        Task<ExchangeRate?> GetLatestActiveRateAsync(string fromCurrency, string toCurrency);

        /// <summary>
        /// Gets the timestamp of the most recently fetched active exchange rate, or null if none exist.
        /// </summary>
        Task<DateTimeOffset?> GetLatestActiveFetchedAtAsync();

        /// <summary>
        /// Deactivates currently active rates (preserving history) and inserts a new batch in one transaction.
        /// </summary>
        Task ReplaceActiveRatesAsync(IReadOnlyCollection<ExchangeRate> newRates, DateTimeOffset timestamp);
    }
}
