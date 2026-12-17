using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using VoxSpend.Core.Interfaces;

namespace VoxSpend.Core.Services
{
    /// <summary>
    /// Background service that automatically updates exchange rates on a configurable schedule
    /// </summary>
    public class ExchangeRateBackgroundService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<ExchangeRateBackgroundService> _logger;
        private readonly IConfiguration _configuration;
        private readonly TimeSpan _updateInterval;
        private int _consecutiveFailures = 0;

        public ExchangeRateBackgroundService(
            IServiceProvider serviceProvider,
            ILogger<ExchangeRateBackgroundService> logger,
            IConfiguration configuration)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
            _configuration = configuration;

            // Get update interval from configuration (default: 24 hours, minimum 15 minutes)
            var intervalHours = _configuration.GetValue<double>("ExchangeRates:UpdateIntervalHours", 24.0);
            _updateInterval = TimeSpan.FromHours(Math.Max(0.25, intervalHours));

            _logger.LogInformation("Exchange rate background service initialized with {IntervalHours} hour update interval", _updateInterval.TotalHours);
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Exchange rate background service starting");

            try
            {
                // Wait a bit on startup to let the application fully initialize
                await Task.Delay(TimeSpan.FromMinutes(2), stoppingToken);

                while (!stoppingToken.IsCancellationRequested)
                {
                    var delay = _updateInterval;
                    try
                    {
                        await UpdateExchangeRatesAsync(stoppingToken);
                        _consecutiveFailures = 0;
                    }
                    catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                    {
                        break;
                    }
                    catch (Exception ex)
                    {
                        _consecutiveFailures++;
                        _logger.LogError(ex, "Error in exchange rate background service (failure #{ConsecutiveFailures})", _consecutiveFailures);

                        // Exponential backoff: 1hr, 2hr, 4hr, 8hr, capped at 8 hours
                        var backoffHours = Math.Min(Math.Pow(2, _consecutiveFailures - 1), 8);
                        delay = TimeSpan.FromHours(backoffHours);

                        _logger.LogInformation("Backing off for {BackoffHours} hours due to consecutive failures", backoffHours);
                    }

                    await Task.Delay(delay, stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // Expected when shutting down
            }

            _logger.LogInformation("Exchange rate background service stopping");
        }

        private async Task UpdateExchangeRatesAsync(CancellationToken cancellationToken)
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var currencyRateService = scope.ServiceProvider.GetRequiredService<ICurrencyRateService>();

                // Check if rates actually need updating
                var shouldUpdate = await currencyRateService.ShouldUpdateRatesAsync();
                if (!shouldUpdate)
                {
                    _logger.LogDebug("Exchange rates are still current, skipping update");
                    return;
                }

                _logger.LogInformation("Starting scheduled exchange rate update");
                
                var success = await currencyRateService.UpdateExchangeRatesAsync();
                
                if (success)
                {
                    _consecutiveFailures = 0; // Reset failure counter on success
                    _logger.LogInformation("Successfully updated exchange rates");
                }
                else
                {
                    _consecutiveFailures++;
                    _logger.LogWarning("Failed to update exchange rates - API may be unavailable (failure #{ConsecutiveFailures})", _consecutiveFailures);
                    
                    // Don't throw exception for API failures, just log and continue
                    // This prevents the service from stopping due to temporary API issues
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating exchange rates in background service");
                throw; // Re-throw to trigger retry logic in ExecuteAsync
            }
        }

        public override async Task StopAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("Exchange rate background service stop requested");
            await base.StopAsync(cancellationToken);
        }
    }
}