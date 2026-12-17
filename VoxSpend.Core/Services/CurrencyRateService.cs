using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using VoxSpend.Core.Configuration;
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
        private const string RateCacheKeyPrefix = "exchangerate:";
        private static readonly TimeSpan ValidRateCacheDuration = TimeSpan.FromMinutes(30);
        private static readonly TimeSpan HistoricalRateCacheDuration = TimeSpan.FromHours(24);
        private static readonly TimeSpan StaleRateCacheDuration = TimeSpan.FromMinutes(10);
        private static readonly TimeSpan MissingRateCacheDuration = TimeSpan.FromMinutes(5);

        private readonly IExchangeRateRepository _exchangeRateRepository;
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;
        private readonly ILogger<CurrencyRateService> _logger;
        private readonly string _apiKey;
        private readonly string _baseUrl = "https://data.fixer.io/api";
        private readonly IRepository<Account>? _accountRepository;
        private readonly IRepository<User>? _userRepository;
        private readonly ICacheService? _cacheService;

        /// <summary>Upper bound on currencies fetched per update (each pair is stored, so rows grow with its square).</summary>
        internal const int MaxFetchedCurrencies = 40;

        private sealed record CachedRateEntry(decimal? Rate);
        private sealed record CachedHistoricalQuote(bool Found, decimal Rate, DateTimeOffset FetchedAt);

        public CurrencyRateService(
            IExchangeRateRepository exchangeRateRepository,
            HttpClient httpClient,
            IConfiguration configuration,
            ILogger<CurrencyRateService> logger,
            IRepository<Account>? accountRepository = null,
            IRepository<User>? userRepository = null,
            ICacheService? cacheService = null)
        {
            _accountRepository = accountRepository;
            _userRepository = userRepository;
            _cacheService = cacheService;
            _exchangeRateRepository = exchangeRateRepository;
            _httpClient = httpClient;
            _configuration = configuration;
            _logger = logger;
            _apiKey = ConfigurationPlaceholder.UsableOrNull(_configuration["ExternalServices:FixerIO:ApiKey"]) ?? "";
        }

        public async Task<decimal?> GetExchangeRateAsync(string fromCurrency, string toCurrency)
        {
            var from = fromCurrency.ToUpperInvariant();
            var to = toCurrency.ToUpperInvariant();

            if (from == to)
                return 1.0m;

            var canCache = _cacheService != null && IsCurrencyCodeShape(from) && IsCurrencyCodeShape(to);
            var cacheKey = $"{RateCacheKeyPrefix}{from}:{to}";
            if (canCache)
            {
                var cached = await _cacheService!.GetAsync<CachedRateEntry>(cacheKey);
                if (cached != null)
                    return cached.Rate;
            }

            try
            {
                // First try direct active rate
                var existingRate = await _exchangeRateRepository.GetLatestActiveRateAsync(from, to);
                if (IsValidPositiveRate(existingRate))
                {
                    await CacheRateAsync(canCache, cacheKey, existingRate!.Rate, ValidRateCacheDuration);
                    return existingRate.Rate;
                }

                // Try reverse active rate (more likely to exist)
                var reverseRate = await _exchangeRateRepository.GetLatestActiveRateAsync(to, from);
                if (IsValidPositiveRate(reverseRate))
                {
                    var computedRate = 1 / reverseRate!.Rate;
                    await CacheRateAsync(canCache, cacheKey, computedRate, ValidRateCacheDuration);
                    return computedRate;
                }

                // NEVER auto-update rates here to preserve API quota; reuse fetched rows as stale fallback
                if (existingRate is { Rate: > 0 })
                {
                    _logger.LogWarning("Using stale exchange rate for {FromCurrency} to {ToCurrency} from {FetchedAt}",
                        from, to, existingRate.FetchedAt);
                    await CacheRateAsync(canCache, cacheKey, existingRate.Rate, StaleRateCacheDuration);
                    return existingRate.Rate;
                }

                if (reverseRate is { Rate: > 0 })
                {
                    _logger.LogWarning("Using stale reverse exchange rate for {FromCurrency} to {ToCurrency} from {FetchedAt}",
                        from, to, reverseRate.FetchedAt);
                    var computedRate = 1 / reverseRate.Rate;
                    await CacheRateAsync(canCache, cacheKey, computedRate, StaleRateCacheDuration);
                    return computedRate;
                }

                _logger.LogWarning("No exchange rate found for {FromCurrency} to {ToCurrency}. Background service will update rates on schedule.",
                    from, to);
                await CacheRateAsync(canCache, cacheKey, null, MissingRateCacheDuration);
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting exchange rate for {FromCurrency} to {ToCurrency}", from, to);
                return null;
            }
        }

        private static bool IsCurrencyCodeShape(string code) =>
            code.Length == 3 && code.All(char.IsAsciiLetterUpper);

        private static bool IsValidPositiveRate(ExchangeRate? rate) =>
            rate is { Rate: > 0 } && IsRateValid(rate);

        private Task CacheRateAsync(bool canCache, string cacheKey, decimal? rate, TimeSpan duration) =>
            canCache
                ? _cacheService!.SetAsync(cacheKey, new CachedRateEntry(rate), duration)
                : Task.CompletedTask;

        /// <summary>Currencies of active accounts and of users' report (default) currencies.</summary>
        internal async Task<IReadOnlyList<string>> GetCurrenciesInUseAsync()
        {
            var inUse = new List<string>();
            if (_accountRepository != null)
                inUse.AddRange((await _accountRepository.GetQueryable().AsNoTracking().Where(a => a.IsActive).Select(a => a.Currency).Distinct().ToListAsync()).Select(c => c.ToString()));
            if (_userRepository != null)
                inUse.AddRange((await _userRepository.GetQueryable().AsNoTracking().Select(u => u.DefaultCurrency).Distinct().ToListAsync()).Select(c => c.ToString()));
            return inUse;
        }

        public async Task<Models.RateQuote?> GetRateOnAsync(string fromCurrency, string toCurrency, DateOnly date)
        {
            var from = fromCurrency.ToUpperInvariant();
            var to = toCurrency.ToUpperInvariant();
            if (from == to)
                return new Models.RateQuote(1m, DateTimeOffset.UtcNow);

            var canCache = _cacheService != null && IsCurrencyCodeShape(from) && IsCurrencyCodeShape(to);
            var cacheKey = $"{RateCacheKeyPrefix}on:{from}:{to}:{date:yyyyMMdd}";
            if (canCache)
            {
                var cached = await _cacheService!.GetAsync<CachedHistoricalQuote>(cacheKey);
                if (cached != null)
                    return cached.Found ? new Models.RateQuote(cached.Rate, cached.FetchedAt) : null;
            }

            var endOfDay = new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero).AddDays(1);
            var rates = _exchangeRateRepository.GetQueryable().AsNoTracking();

            // Inactive rows are older fetches: still the right rate for their day
            var direct = await rates
                .Where(r => r.FromCurrency == from && r.ToCurrency == to && r.FetchedAt < endOfDay)
                .OrderByDescending(r => r.FetchedAt)
                .FirstOrDefaultAsync();
            if (direct != null)
                return await CacheHistoricalQuoteAsync(canCache, cacheKey, date, new Models.RateQuote(direct.Rate, direct.FetchedAt));

            var reverse = await rates
                .Where(r => r.FromCurrency == to && r.ToCurrency == from && r.FetchedAt < endOfDay && r.Rate != 0)
                .OrderByDescending(r => r.FetchedAt)
                .FirstOrDefaultAsync();
            if (reverse != null)
                return await CacheHistoricalQuoteAsync(canCache, cacheKey, date, new Models.RateQuote(1 / reverse.Rate, reverse.FetchedAt));

            // Before the first stored rate (e.g. a transaction dated before rates were fetched): the earliest one
            var later = await rates
                .Where(r => ((r.FromCurrency == from && r.ToCurrency == to) || (r.FromCurrency == to && r.ToCurrency == from)) && r.Rate != 0)
                .OrderBy(r => r.FetchedAt)
                .FirstOrDefaultAsync();
            if (later == null)
            {
                await CacheHistoricalQuoteAsync(canCache, cacheKey, date, null);
                return null;
            }

            return await CacheHistoricalQuoteAsync(
                canCache,
                cacheKey,
                date,
                new Models.RateQuote(later.FromCurrency == from ? later.Rate : 1 / later.Rate, later.FetchedAt));
        }

        private async Task<Models.RateQuote?> CacheHistoricalQuoteAsync(
            bool canCache,
            string cacheKey,
            DateOnly date,
            Models.RateQuote? quote)
        {
            if (!canCache)
                return quote;

            var entry = quote != null
                ? new CachedHistoricalQuote(true, quote.Rate, quote.FetchedAt)
                : new CachedHistoricalQuote(false, 0m, default);

            var duration = quote != null && date < DateOnly.FromDateTime(DateTime.UtcNow)
                ? HistoricalRateCacheDuration
                : MissingRateCacheDuration;

            await _cacheService!.SetAsync(cacheKey, entry, duration);
            return quote;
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
                var supportedCurrencies = await GetSupportedCurrenciesInternalAsync(includeEur: false);
                
                var symbolsParam = string.Join(",", supportedCurrencies);
                var url = $"{_baseUrl}/latest?access_key={_apiKey}&base=EUR&symbols={symbolsParam}";
                
                _logger.LogInformation("Fetching exchange rates for {CurrencyCount} currencies: {Currencies}", supportedCurrencies.Length, symbolsParam);
                
                var response = await _httpClient.GetAsync(url);
                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogError("Failed to fetch exchange rates. Status: {StatusCode}", response.StatusCode);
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

                var validRates = ParseValidRates(apiResponse.Rates);
                if (validRates.Count == 0)
                {
                    _logger.LogError("Invalid API response: no positive exchange rates returned.");
                    return false;
                }

                var timestamp = DateTimeOffset.UtcNow;
                var ratesToStore = BuildExchangeRateEntities(validRates, timestamp);

                // Deactivate old active rates and insert new batch in one transaction, then clear cached entries
                await _exchangeRateRepository.ReplaceActiveRatesAsync(ratesToStore, timestamp);
                if (_cacheService != null)
                {
                    await _cacheService.RemoveByPatternAsync($"{RateCacheKeyPrefix}*");
                }

                var directRates = ratesToStore.Count(r => r.Source == "fixer.io");
                var calculatedRates = ratesToStore.Count(r => r.Source == "fixer.io-calculated");

                _logger.LogInformation("Successfully stored {TotalRates} exchange rates from single API call: {DirectRates} direct rates + {CalculatedRates} calculated cross-rates. Supports {CurrencyPairs} currency pairs!",
                    ratesToStore.Count, directRates, calculatedRates, validRates.Count * validRates.Count);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating exchange rates from API");
                return false;
            }
        }

        private static Dictionary<string, decimal> ParseValidRates(IDictionary<string, decimal> rawRates)
        {
            var validRates = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
            foreach (var rate in rawRates)
            {
                if (rate.Value > 0)
                    validRates[rate.Key.ToUpperInvariant()] = rate.Value;
            }
            return validRates;
        }

        private static List<ExchangeRate> BuildExchangeRateEntities(
            IReadOnlyDictionary<string, decimal> validRates,
            DateTimeOffset timestamp)
        {
            var ratesToStore = new List<ExchangeRate>();

            foreach (var (currency, rate) in validRates)
            {
                ratesToStore.Add(CreateRateEntity("EUR", currency, rate, timestamp, "fixer.io"));
                ratesToStore.Add(CreateRateEntity(currency, "EUR", 1 / rate, timestamp, "fixer.io"));
            }

            // Generate cross-currency rates (e.g., USD to GBP) to avoid per-pair API calls
            foreach (var (fromCurrency, fromRate) in validRates)
            {
                foreach (var (toCurrency, toRate) in validRates)
                {
                    if (fromCurrency != toCurrency)
                    {
                        ratesToStore.Add(CreateRateEntity(fromCurrency, toCurrency, toRate / fromRate, timestamp, "fixer.io-calculated"));
                    }
                }
            }

            return ratesToStore;
        }

        private static ExchangeRate CreateRateEntity(
            string fromCurrency,
            string toCurrency,
            decimal rate,
            DateTimeOffset timestamp,
            string source) => new()
        {
            FromCurrency = fromCurrency,
            ToCurrency = toCurrency,
            Rate = rate,
            FetchedAt = timestamp,
            Source = source,
            IsActive = true,
            CreatedAt = timestamp,
            UpdatedAt = timestamp
        };

        public async Task<decimal> ConvertCurrencyAsync(decimal amount, string fromCurrency, string toCurrency)
        {
            if (fromCurrency.Equals(toCurrency, StringComparison.OrdinalIgnoreCase))
                return amount;

            var rate = await GetExchangeRateAsync(fromCurrency, toCurrency);
            if (rate.HasValue)
            {
                return Math.Round(amount * rate.Value, 2);
            }

            _logger.LogWarning("Cannot convert {Amount} from {FromCurrency} to {ToCurrency} - no rate available",
                amount, fromCurrency, toCurrency);
            return amount; // Return original amount if conversion fails
        }

        public async Task<bool> ShouldUpdateRatesAsync()
        {
            try
            {
                var latestFetchedAt = await _exchangeRateRepository.GetLatestActiveFetchedAtAsync();

                if (latestFetchedAt == null)
                {
                    _logger.LogInformation("No exchange rates found in database - update needed");
                    return true;
                }

                // Conservative - update every 23 hours
                const double updateThresholdHours = 23.0;
                var threshold = DateTimeOffset.UtcNow.AddHours(-updateThresholdHours);

                var shouldUpdate = latestFetchedAt.Value < threshold;

                if (shouldUpdate)
                {
                    _logger.LogInformation("Exchange rates are {Age:F1} hours old - update needed",
                        (DateTimeOffset.UtcNow - latestFetchedAt.Value).TotalHours);
                }
                else
                {
                    _logger.LogDebug("Exchange rates are {Age:F1} hours old - still current",
                        (DateTimeOffset.UtcNow - latestFetchedAt.Value).TotalHours);
                }

                return shouldUpdate;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking if rates should be updated");
                return true; // Default to updating on error
            }
        }

        private async Task<string[]> GetSupportedCurrenciesInternalAsync(bool includeEur)
        {
            var configured = _configuration.GetSection("ExchangeRates:SupportedCurrencies").Get<string[]>()
                ?? new[] { "USD", "GBP", "JPY", "AUD", "CAD", "CHF", "CNY", "SEK", "NZD", "MXN", "SGD", "HKD", "NOK", "TRY", "RUB", "INR", "BRL", "ZAR", "KRW", "MYR", "THB", "PHP" };

            var merged = configured
                .Concat(await GetCurrenciesInUseAsync())
                .Select(c => c.Trim().ToUpperInvariant())
                .Where(c => c.Length > 0);

            if (includeEur)
            {
                merged = merged.Append("EUR");
            }
            else
            {
                merged = merged.Where(c => c != "EUR");
            }

            return merged.Distinct().Take(MaxFetchedCurrencies).ToArray();
        }

        public async Task<DateTimeOffset?> GetLastUpdatedAtAsync(string? fromCurrency = null, string? toCurrency = null)
        {
            if (!string.IsNullOrWhiteSpace(fromCurrency) && !string.IsNullOrWhiteSpace(toCurrency))
            {
                var from = fromCurrency.ToUpperInvariant();
                var to = toCurrency.ToUpperInvariant();
                if (from != to)
                {
                    var direct = await _exchangeRateRepository.GetLatestActiveRateAsync(from, to);
                    if (direct != null)
                        return direct.FetchedAt;

                    var reverse = await _exchangeRateRepository.GetLatestActiveRateAsync(to, from);
                    if (reverse != null)
                        return reverse.FetchedAt;
                }
            }

            return await _exchangeRateRepository.GetLatestActiveFetchedAtAsync();
        }

        public Task<int> GetActiveRateCountAsync() =>
            _exchangeRateRepository.CountAsync(r => r.IsActive);

        public async Task<IReadOnlyList<string>> GetSupportedCurrenciesAsync() =>
            await GetSupportedCurrenciesInternalAsync(includeEur: true);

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