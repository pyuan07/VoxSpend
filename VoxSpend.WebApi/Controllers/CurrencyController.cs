using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VoxSpend.Core.Interfaces;
using VoxSpend.WebApi.Models.Common;

namespace VoxSpend.WebApi.Controllers
{
    /// <summary>
    /// Controller for currency and exchange rate operations
    /// Provides clean separation from transfer logic
    /// </summary>
    public class CurrencyController : BaseController
    {
        private readonly ICurrencyRateService _currencyRateService;

        public CurrencyController(
            ICurrencyRateService currencyRateService)
        {
            _currencyRateService = currencyRateService;
        }

        /// <summary>
        /// Get current exchange rate between two currencies
        /// Optimized for caching and frontend display
        /// </summary>
        /// <param name="fromCurrency">Source currency (e.g., SGD)</param>
        /// <param name="toCurrency">Target currency (e.g., MYR)</param>
        /// <returns>Exchange rate information with metadata</returns>
        [HttpGet("rate/{fromCurrency}/{toCurrency}")]
        public async Task<ActionResult<ApiResponse<ExchangeRateResponse>>> GetExchangeRate(
            string fromCurrency, 
            string toCurrency)
        {
            try
            {
                // Validate currency codes
                if (string.IsNullOrWhiteSpace(fromCurrency) || string.IsNullOrWhiteSpace(toCurrency))
                {
                    return BadRequest(new ApiResponse<ExchangeRateResponse>
                    {
                        Success = false,
                        Message = "Invalid currency codes provided"
                    });
                }

                // Normalize currency codes
                fromCurrency = fromCurrency.ToUpperInvariant();
                toCurrency = toCurrency.ToUpperInvariant();

                // Same currency check
                if (fromCurrency == toCurrency)
                {
                    return Ok(new ApiResponse<ExchangeRateResponse>
                    {
                        Success = true,
                        Data = new ExchangeRateResponse
                        {
                            FromCurrency = fromCurrency,
                            ToCurrency = toCurrency,
                            Rate = 1.0m,
                            IsAvailable = true,
                            LastUpdated = DateTimeOffset.UtcNow,
                            Source = "Same currency",
                            Age = TimeSpan.Zero
                        },
                        Message = "Same currency - no conversion needed"
                    });
                }

                // Get exchange rate and metadata from service
                var rate = await _currencyRateService.GetExchangeRateAsync(fromCurrency, toCurrency);
                var lastUpdated = await _currencyRateService.GetLastUpdatedAtAsync(fromCurrency, toCurrency);
                var age = lastUpdated.HasValue ? DateTimeOffset.UtcNow - lastUpdated.Value : TimeSpan.Zero;

                var response = new ExchangeRateResponse
                {
                    FromCurrency = fromCurrency,
                    ToCurrency = toCurrency,
                    Rate = rate,
                    IsAvailable = rate.HasValue,
                    LastUpdated = lastUpdated,
                    Source = rate.HasValue ? "fixer.io" : "Not available",
                    Age = age
                };

                string message;
                if (!rate.HasValue)
                    message = $"Exchange rate not available for {fromCurrency} to {toCurrency}";
                else if (lastUpdated.HasValue)
                    message = $"Exchange rate retrieved successfully (last updated {age.TotalHours:F1} hours ago)";
                else
                    message = "Exchange rate retrieved successfully";

                return Ok(new ApiResponse<ExchangeRateResponse>
                {
                    Success = true,
                    Data = response,
                    Message = message
                });
            }
            catch (Exception ex)
            {
                return HandleException(ex, "Failed to retrieve exchange rate");
            }
        }

        /// <summary>
        /// Manually trigger exchange rate update
        /// Use sparingly due to API rate limits
        /// </summary>
        [HttpPost("update-rates")]
        public async Task<ActionResult<ApiResponse<ExchangeRateUpdateResult>>> UpdateExchangeRates()
        {
            try
            {
                // Check if rates actually need updating to avoid wasting API calls
                var shouldUpdate = await _currencyRateService.ShouldUpdateRatesAsync();
                if (!shouldUpdate)
                {
                    return Ok(new ApiResponse<ExchangeRateUpdateResult>
                    {
                        Success = true,
                        Data = new ExchangeRateUpdateResult
                        {
                            Updated = false,
                            Message = "Exchange rates are current - no update needed",
                            RatesCount = 0,
                            LastUpdate = DateTimeOffset.UtcNow
                        },
                        Message = "Exchange rates are current"
                    });
                }

                var success = await _currencyRateService.UpdateExchangeRatesAsync();
                
                var result = new ExchangeRateUpdateResult
                {
                    Updated = success,
                    Message = success ? "Exchange rates updated successfully" : "Failed to update exchange rates",
                    RatesCount = success ? await _currencyRateService.GetActiveRateCountAsync() : 0,
                    LastUpdate = DateTimeOffset.UtcNow
                };

                return Ok(new ApiResponse<ExchangeRateUpdateResult>
                {
                    Success = success,
                    Data = result,
                    Message = result.Message
                });
            }
            catch (Exception ex)
            {
                return HandleException(ex, "Failed to update exchange rates");
            }
        }

        /// <summary>
        /// Get list of supported currencies for transfers
        /// </summary>
        [HttpGet("supported")]
        public async Task<ActionResult<ApiResponse<SupportedCurrenciesResponse>>> GetSupportedCurrencies()
        {
            try
            {
                var supportedCurrencies = (await _currencyRateService.GetSupportedCurrenciesAsync()).ToArray();
                var lastUpdated = await _currencyRateService.GetLastUpdatedAtAsync();

                var response = new SupportedCurrenciesResponse
                {
                    Currencies = supportedCurrencies,
                    LastUpdated = lastUpdated,
                    TotalCount = supportedCurrencies.Length
                };

                return Ok(new ApiResponse<SupportedCurrenciesResponse>
                {
                    Success = true,
                    Data = response,
                    Message = $"Retrieved {supportedCurrencies.Length} supported currencies"
                });
            }
            catch (Exception ex)
            {
                return HandleException(ex, "Failed to get supported currencies");
            }
        }
    }

    #region Response Models

    /// <summary>
    /// Response model for exchange rate information
    /// Includes metadata for better frontend display
    /// </summary>
    public class ExchangeRateResponse
    {
        public string FromCurrency { get; set; } = string.Empty;
        public string ToCurrency { get; set; } = string.Empty;
        public decimal? Rate { get; set; }
        public bool IsAvailable { get; set; }
        /// <summary>When the stored rate was fetched; null when no rate is stored.</summary>
        public DateTimeOffset? LastUpdated { get; set; }
        public string Source { get; set; } = string.Empty;
        public TimeSpan Age { get; set; }
    }

    /// <summary>
    /// Response model for exchange rate update operations
    /// </summary>
    public class ExchangeRateUpdateResult
    {
        public bool Updated { get; set; }
        public string Message { get; set; } = string.Empty;
        public int RatesCount { get; set; }
        public DateTimeOffset LastUpdate { get; set; }
    }

    /// <summary>
    /// Response model for supported currencies
    /// </summary>
    public class SupportedCurrenciesResponse
    {
        public string[] Currencies { get; set; } = Array.Empty<string>();
        /// <summary>When the stored rate was fetched; null when no rate is stored.</summary>
        public DateTimeOffset? LastUpdated { get; set; }
        public int TotalCount { get; set; }
    }

    #endregion
}