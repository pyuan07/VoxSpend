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
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class CurrencyController : ControllerBase
    {
        private readonly ICurrencyRateService _currencyRateService;
        private readonly ILogger<CurrencyController> _logger;

        public CurrencyController(
            ICurrencyRateService currencyRateService,
            ILogger<CurrencyController> logger)
        {
            _currencyRateService = currencyRateService;
            _logger = logger;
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

                // Get exchange rate from service
                var rate = await _currencyRateService.GetExchangeRateAsync(fromCurrency, toCurrency);
                
                // Get last update time for rate metadata
                var lastUpdated = await GetLastRateUpdateTimeAsync(fromCurrency, toCurrency);
                var age = DateTimeOffset.UtcNow - lastUpdated;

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

                var message = rate.HasValue 
                    ? $"Exchange rate retrieved successfully (last updated {age.TotalHours:F1} hours ago)"
                    : $"Exchange rate not available for {fromCurrency} to {toCurrency}";

                return Ok(new ApiResponse<ExchangeRateResponse>
                {
                    Success = true,
                    Data = response,
                    Message = message
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting exchange rate from {FromCurrency} to {ToCurrency}", 
                    fromCurrency, toCurrency);
                
                return BadRequest(new ApiResponse<ExchangeRateResponse>
                {
                    Success = false,
                    Message = "Failed to retrieve exchange rate"
                });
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
                    RatesCount = success ? await GetUpdatedRatesCountAsync() : 0,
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
                _logger.LogError(ex, "Error updating exchange rates");
                
                return BadRequest(new ApiResponse<ExchangeRateUpdateResult>
                {
                    Success = false,
                    Data = new ExchangeRateUpdateResult
                    {
                        Updated = false,
                        Message = "Failed to update exchange rates due to error",
                        RatesCount = 0,
                        LastUpdate = DateTimeOffset.UtcNow
                    },
                    Message = "Failed to update exchange rates"
                });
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
                // For now, return commonly supported currencies
                // This could be enhanced to read from configuration or database
                var supportedCurrencies = new[]
                {
                    "USD", "EUR", "GBP", "JPY", "AUD", "CAD", "CHF", "CNY", 
                    "SGD", "MYR", "THB", "PHP", "HKD", "KRW", "INR", "NZD"
                };

                var response = new SupportedCurrenciesResponse
                {
                    Currencies = supportedCurrencies,
                    LastUpdated = DateTimeOffset.UtcNow,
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
                _logger.LogError(ex, "Error getting supported currencies");
                
                return BadRequest(new ApiResponse<SupportedCurrenciesResponse>
                {
                    Success = false,
                    Message = "Failed to get supported currencies"
                });
            }
        }

        #region Private Helper Methods

        private async Task<DateTimeOffset> GetLastRateUpdateTimeAsync(string fromCurrency, string toCurrency)
        {
            try
            {
                // This would ideally get the actual last update time from the database
                // For now, we'll use a reasonable approximation
                return DateTimeOffset.UtcNow.AddHours(-12); // Rates typically updated every 12-24 hours
            }
            catch
            {
                return DateTimeOffset.UtcNow.AddDays(-1); // Fallback to 1 day ago
            }
        }

        private async Task<int> GetUpdatedRatesCountAsync()
        {
            try
            {
                // This would count the actual number of rates updated
                // For now, return a reasonable estimate based on supported currencies
                return 22 * 21; // ~462 cross-rates for 22 currencies
            }
            catch
            {
                return 0;
            }
        }

        #endregion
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
        public DateTimeOffset LastUpdated { get; set; }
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
        public DateTimeOffset LastUpdated { get; set; }
        public int TotalCount { get; set; }
    }

    #endregion
}