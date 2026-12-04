using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using VoxSpend.Core.Interfaces;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Interfaces.Repositories;

namespace VoxSpend.Core.Services
{
    /// <summary>
    /// Service for managing currency exchange rates using Fixer.io API
    /// </summary>
    public class CurrencyRateService : ICurrencyRateService
    {
        private readonly IRepository<ExchangeRate> _exchangeRateRepository;
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;
        private readonly ILogger<CurrencyRateService> _logger;
        private readonly string _apiKey;
        private readonly string _baseUrl = "https://data.fixer.io/api";
        private readonly IRepository<Account>? _accountRepository;
        private readonly IRepository<User>? _userRepository;

        /// <summary>Upper bound on currencies fetched per update (each pair is stored, so rows grow with its square).</summary>
        internal const int MaxFetchedCurrencies = 40;

        public CurrencyRateService(
            IRepository<ExchangeRate> exchangeRateRepository,
            HttpClient httpClient,
            IConfiguration configuration,
            ILogger<CurrencyRateService> logger,
            IRepository<Account>? accountRepository = null,
            IRepository<User>? userRepository = null)
        {
            _accountRepository = accountRepository;
            _userRepository = userRepository;
            _exchangeRateRepository = exchangeRateRepository;
            _httpClient = httpClient;
            _configuration = configuration;
            _logger = logger;
            _apiKey = _configuration["ExternalServices:FixerIO:ApiKey"] ?? "";
        }

        public async Task<decimal?> GetExchangeRateAsync(string fromCurrency, string toCurrency)
        {
            if (fromCurrency.Equals(toCurrency, StringComparison.OrdinalIgnoreCase))
                return 1.0m;

            try
            {
                // First try to get from database
                var existingRate = await GetLatestStoredRateAsync(fromCurrency, toCurrency);
                if (existingRate != null && IsRateValid(existingRate))
                {
                    return existingRate.Rate;
                }

                // Try reverse rate (more likely to exist)
                var reverseRate = await GetLatestStoredRateAsync(toCurrency, fromCurrency);
                if (reverseRate != null && IsRateValid(reverseRate))
                {
                    return 1 / reverseRate.Rate;
                }

                // NEVER auto-update rates here to preserve API quota
                // Background service handles updates on schedule
                
                // Try to use any available rate even if older (fallback)
                existingRate = await GetLatestStoredRateAsync(fromCurrency, toCurrency);
                if (existingRate != null)
                {
                    _logger.LogWarning($"Using stale exchange rate for {fromCurrency} to {toCurrency} from {existingRate.FetchedAt}");
                    return existingRate.Rate;
                }

                reverseRate = await GetLatestStoredRateAsync(toCurrency, fromCurrency);
                if (reverseRate != null)
                {
                    _logger.LogWarning($"Using stale reverse exchange rate for {fromCurrency} to {toCurrency} from {reverseRate.FetchedAt}");
                    return 1 / reverseRate.Rate;
                }

                _logger.LogWarning($"No exchange rate found for {fromCurrency} to {toCurrency}. Background service will update rates on schedule.");
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting exchange rate for {fromCurrency} to {toCurrency}");
                return null;
            }
        }

        /// <summary>Currencies of active accounts and of users' report (default) currencies.</summary>
        internal async Task<IReadOnlyList<string>> GetCurrenciesInUseAsync()
        {
            var inUse = new List<string>();
            if (_accountRepository != null)
                inUse.AddRange((await _accountRepository.GetQueryable().Where(a => a.IsActive).Select(a => a.Currency).Distinct().ToListAsync()).Select(c => c.ToString()));
            if (_userRepository != null)
                inUse.AddRange((await _userRepository.GetQueryable().Select(u => u.DefaultCurrency).Distinct().ToListAsync()).Select(c => c.ToString()));
            return inUse;
        }

        public async Task<Models.RateQuote?> GetRateOnAsync(string fromCurrency, string toCurrency, DateOnly date)
        {
            var from = fromCurrency.ToUpperInvariant();
            var to = toCurrency.ToUpperInvariant();
            if (from == to)
                return new Models.RateQuote(1m, DateTimeOffset.UtcNow);

            var endOfDay = new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero).AddDays(1);
            var rates = _exchangeRateRepository.GetQueryable();

            // Inactive rows are older fetches: still the right rate for their day
            var direct = await rates
                .Where(r => r.FromCurrency == from && r.ToCurrency == to && r.FetchedAt < endOfDay)
                .OrderByDescending(r => r.FetchedAt)
                .FirstOrDefaultAsync();
            if (direct != null)
                return new Models.RateQuote(direct.Rate, direct.FetchedAt);

            var reverse = await rates
                .Where(r => r.FromCurrency == to && r.ToCurrency == from && r.FetchedAt < endOfDay && r.Rate != 0)
                .OrderByDescending(r => r.FetchedAt)
                .FirstOrDefaultAsync();
            if (reverse != null)
                return new Models.RateQuote(1 / reverse.Rate, reverse.FetchedAt);

            // Before the first stored rate (e.g. a transaction dated before rates were fetched): the earliest one
            var later = await rates
                .Where(r => ((r.FromCurrency == from && r.ToCurrency == to) || (r.FromCurrency == to && r.ToCurrency == from)) && r.Rate != 0)
                .OrderBy(r => r.FetchedAt)
                .FirstOrDefaultAsync();
            if (later == null)
                return null;
            return new Models.RateQuote(later.FromCurrency == from ? later.Rate : 1 / later.Rate, later.FetchedAt);
        }

        public async Task<decimal> GetDefaultExchangeRateAsync(string fromCurrency, string toCurrency)
        {
            var rate = await GetExchangeRateAsync(fromCurrency, toCurrency);
            return rate ?? 1.0m; // Return 1:1 ratio as fallback
        }

        public async Task<bool> UpdateExchangeRatesAsync()
        {
            if (string.IsNullOrEmpty(_apiKey))
            {
                _logger.LogWarning("Fixer.io API key not configured. Cannot update exchange rates.");
                return false;
            }

            try
            {
                // Get configurable supported currencies from appsettings
                var configured = _configuration.GetSection("ExchangeRates:SupportedCurrencies").Get<string[]>() 
                    ?? new[] { "USD", "GBP", "JPY", "AUD", "CAD", "CHF", "CNY", "SEK", "NZD", "MXN", "SGD", "HKD", "NOK", "TRY", "RUB", "INR", "BRL", "ZAR", "KRW", "MYR", "THB", "PHP" };
                // Plus every currency someone actually holds or reports in, so any account can be converted
                var supportedCurrencies = configured
                    .Concat(await GetCurrenciesInUseAsync())
                    .Select(c => c.ToUpperInvariant())
                    .Where(c => c != "EUR")
                    .Distinct()
                    .Take(MaxFetchedCurrencies)
                    .ToArray();
                
                var symbolsParam = string.Join(",", supportedCurrencies);
                var url = $"{_baseUrl}/latest?access_key={_apiKey}&base=EUR&symbols={symbolsParam}";
                
                _logger.LogInformation("Fetching exchange rates for {CurrencyCount} currencies: {Currencies}", supportedCurrencies.Length, symbolsParam);
                
                var response = await _httpClient.GetAsync(url);
                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogError($"Failed to fetch exchange rates. Status: {response.StatusCode}");
                    return false;
                }

                var jsonContent = await response.Content.ReadAsStringAsync();
                _logger.LogDebug("Fixer.io API response: {Response}", jsonContent);
                
                var apiResponse = JsonSerializer.Deserialize<FixerApiResponse>(jsonContent);

                if (apiResponse?.Success != true || apiResponse.Rates == null)
                {
                    _logger.LogError("Invalid API response. Success: {Success}, Rates: {Rates}, Error: {Error}, Raw: {RawResponse}", 
                        apiResponse?.Success, 
                        apiResponse?.Rates?.Count, 
                        apiResponse?.Error?.Info,
                        jsonContent);
                    return false;
                }

                // Store rates with EUR as base
                var timestamp = DateTimeOffset.UtcNow;
                var ratesToStore = new List<ExchangeRate>();

                // Add EUR to other currencies
                foreach (var rate in apiResponse.Rates)
                {
                    ratesToStore.Add(new ExchangeRate
                    {
                        FromCurrency = "EUR",
                        ToCurrency = rate.Key,
                        Rate = rate.Value,
                        FetchedAt = timestamp,
                        Source = "fixer.io",
                        IsActive = true,
                        CreatedAt = timestamp,
                        UpdatedAt = timestamp
                    });
                }

                // Add reverse rates (other currencies to EUR)
                foreach (var rate in apiResponse.Rates)
                {
                    ratesToStore.Add(new ExchangeRate
                    {
                        FromCurrency = rate.Key,
                        ToCurrency = "EUR",
                        Rate = 1 / rate.Value,
                        FetchedAt = timestamp,
                        Source = "fixer.io",
                        IsActive = true,
                        CreatedAt = timestamp,
                        UpdatedAt = timestamp
                    });
                }

                // Generate cross-currency rates (e.g., USD to GBP, JPY to AUD, etc.)
                // This eliminates the need for additional API calls for currency pairs
                var currencyList = apiResponse.Rates.Keys.ToList();
                foreach (var fromCurrency in currencyList)
                {
                    var fromRate = apiResponse.Rates[fromCurrency]; // Rate from EUR to fromCurrency
                    
                    foreach (var toCurrency in currencyList)
                    {
                        if (fromCurrency != toCurrency) // Skip same currency pairs
                        {
                            var toRate = apiResponse.Rates[toCurrency]; // Rate from EUR to toCurrency
                            var crossRate = toRate / fromRate; // Calculate cross rate
                            
                            ratesToStore.Add(new ExchangeRate
                            {
                                FromCurrency = fromCurrency,
                                ToCurrency = toCurrency,
                                Rate = crossRate,
                                FetchedAt = timestamp,
                                Source = "fixer.io-calculated",
                                IsActive = true,
                                CreatedAt = timestamp,
                                UpdatedAt = timestamp
                            });
                        }
                    }
                }

                // Deactivate old rates
                var existingRates = await _exchangeRateRepository.GetAllAsync();
                foreach (var oldRate in existingRates.Where(r => r.IsActive))
                {
                    oldRate.IsActive = false;
                    oldRate.UpdatedAt = timestamp;
                    await _exchangeRateRepository.UpdateAsync(oldRate);
                }

                // Store new rates
                foreach (var newRate in ratesToStore)
                {
                    await _exchangeRateRepository.AddAsync(newRate);
                }

                var directRates = ratesToStore.Count(r => r.Source == "fixer.io");
                var calculatedRates = ratesToStore.Count(r => r.Source == "fixer.io-calculated");
                
                _logger.LogInformation("Successfully stored {TotalRates} exchange rates from single API call: {DirectRates} direct rates + {CalculatedRates} calculated cross-rates. Supports {CurrencyPairs} currency pairs!", 
                    ratesToStore.Count, directRates, calculatedRates, currencyList.Count * currencyList.Count);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating exchange rates from API");
                return false;
            }
        }

        public async Task<decimal> ConvertCurrencyAsync(decimal amount, string fromCurrency, string toCurrency)
        {
            if (fromCurrency.Equals(toCurrency, StringComparison.OrdinalIgnoreCase))
                return amount;

            var rate = await GetExchangeRateAsync(fromCurrency, toCurrency);
            if (rate.HasValue)
            {
                return Math.Round(amount * rate.Value, 2);
            }

            _logger.LogWarning($"Cannot convert {amount} from {fromCurrency} to {toCurrency} - no rate available");
            return amount; // Return original amount if conversion fails
        }

        public async Task<Dictionary<string, decimal>> GetExchangeRatesForCurrencyAsync(string baseCurrency)
        {
            var rates = new Dictionary<string, decimal>();
            
            try
            {
                var allRates = await _exchangeRateRepository.GetAllAsync();
                var validRates = allRates
                    .Where(r => r.IsActive && 
                               r.FromCurrency.Equals(baseCurrency, StringComparison.OrdinalIgnoreCase) &&
                               IsRateValid(r))
                    .ToList();

                foreach (var rate in validRates)
                {
                    rates[rate.ToCurrency] = rate.Rate;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting exchange rates for currency {baseCurrency}");
            }

            return rates;
        }

        public async Task<bool> ShouldUpdateRatesAsync()
        {
            try
            {
                var latestRate = await _exchangeRateRepository.GetAllAsync();
                var mostRecent = latestRate
                    .Where(r => r.IsActive)
                    .OrderByDescending(r => r.FetchedAt)
                    .FirstOrDefault();

                if (mostRecent == null)
                {
                    _logger.LogInformation("No exchange rates found in database - update needed");
                    return true;
                }

                // Get configurable update threshold (default: 23 hours to be safe)
                var updateThresholdHours = 23.0; // Conservative - update every 23 hours
                var threshold = DateTimeOffset.UtcNow.AddHours(-updateThresholdHours);
                
                var shouldUpdate = mostRecent.FetchedAt < threshold;
                
                if (shouldUpdate)
                {
                    _logger.LogInformation("Exchange rates are {Age:F1} hours old - update needed", 
                        (DateTimeOffset.UtcNow - mostRecent.FetchedAt).TotalHours);
                }
                else
                {
                    _logger.LogDebug("Exchange rates are {Age:F1} hours old - still current", 
                        (DateTimeOffset.UtcNow - mostRecent.FetchedAt).TotalHours);
                }

                return shouldUpdate;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking if rates should be updated");
                return true; // Default to updating on error
            }
        }

        private async Task<ExchangeRate?> GetLatestStoredRateAsync(string fromCurrency, string toCurrency)
        {
            var allRates = await _exchangeRateRepository.GetAllAsync();
            return allRates
                .Where(r => r.IsActive && 
                           r.FromCurrency.Equals(fromCurrency, StringComparison.OrdinalIgnoreCase) &&
                           r.ToCurrency.Equals(toCurrency, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(r => r.FetchedAt)
                .FirstOrDefault();
        }

        private static bool IsRateValid(ExchangeRate rate)
        {
            // Consider rate valid if it's less than 2 days old (48 hours)
            // This gives buffer for background service updates
            return rate.FetchedAt > DateTimeOffset.UtcNow.AddDays(-2);
        }
    }

    // DTO classes for Fixer.io API response
    public class FixerApiResponse
    {
        [JsonPropertyName("success")]
        public bool Success { get; set; }
        
        [JsonPropertyName("timestamp")]
        public long Timestamp { get; set; }
        
        [JsonPropertyName("base")]
        public string Base { get; set; } = string.Empty;
        
        [JsonPropertyName("date")]
        public string Date { get; set; } = string.Empty;
        
        [JsonPropertyName("rates")]
        public Dictionary<string, decimal> Rates { get; set; } = new();
        
        [JsonPropertyName("error")]
        public FixerApiError? Error { get; set; }
    }

    public class FixerApiError
    {
        [JsonPropertyName("code")]
        public int Code { get; set; }
        
        [JsonPropertyName("info")]
        public string Info { get; set; } = string.Empty;
    }
}