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
        /// Fetch and update exchange rates from external API
        /// </summary>
        Task<bool> UpdateExchangeRatesAsync();

        /// <summary>
        /// Convert an amount from one currency to another
        /// </summary>
        Task<decimal> ConvertCurrencyAsync(decimal amount, string fromCurrency, string toCurrency);

        /// <summary>
        /// Get the default exchange rate between two currencies (can be customized by user)
        /// </summary>
        Task<decimal> GetDefaultExchangeRateAsync(string fromCurrency, string toCurrency);

        /// <summary>
        /// Get all available exchange rates for a base currency
        /// </summary>
        Task<Dictionary<string, decimal>> GetExchangeRatesForCurrencyAsync(string baseCurrency);

        /// <summary>
        /// Check if exchange rates need updating (older than 24 hours)
        /// </summary>
        Task<bool> ShouldUpdateRatesAsync();
    }
}