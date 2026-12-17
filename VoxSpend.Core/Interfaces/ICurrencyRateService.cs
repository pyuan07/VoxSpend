namespace VoxSpend.Core.Interfaces
{
    /// <summary>
    /// Service for managing currency exchange rates
    /// </summary>
    public interface ICurrencyRateService
    {
        /// <summary>
        /// Get the latest exchange rate between two currencies
        /// </summary>
        Task<decimal?> GetExchangeRateAsync(string fromCurrency, string toCurrency);

        /// <summary>
        /// The rate for a past (or today's) date: the latest stored rate fetched on or before the end of
        /// <paramref name="date"/> (UTC), else the earliest one after it. Old rates are kept, so a past
        /// transaction converts the same way every time. Null when the pair has never had a rate.
        /// </summary>
        Task<Models.RateQuote?> GetRateOnAsync(string fromCurrency, string toCurrency, DateOnly date);

        /// <summary>
        /// Fetch and update exchange rates from external API
        /// </summary>
        Task<bool> UpdateExchangeRatesAsync();

        /// <summary>
        /// Convert an amount from one currency to another
        /// </summary>
        Task<decimal> ConvertCurrencyAsync(decimal amount, string fromCurrency, string toCurrency);

        /// <summary>
        /// Check if exchange rates need updating (older than 24 hours)
        /// </summary>
        Task<bool> ShouldUpdateRatesAsync();

        /// <summary>
        /// Gets the timestamp of the latest active rate for a pair (or overall if omitted), or null if none exist.
        /// </summary>
        Task<DateTimeOffset?> GetLastUpdatedAtAsync(string? fromCurrency = null, string? toCurrency = null);

        /// <summary>
        /// Counts currently active exchange rate entries stored in the database.
        /// </summary>
        Task<int> GetActiveRateCountAsync();

        /// <summary>
        /// Returns the configured and in-use currency codes supported for rate tracking.
        /// </summary>
        Task<IReadOnlyList<string>> GetSupportedCurrenciesAsync();
    }
}