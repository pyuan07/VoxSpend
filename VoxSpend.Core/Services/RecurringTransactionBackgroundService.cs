using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using VoxSpend.Core.Interfaces;

namespace VoxSpend.Core.Services;

/// <summary>
/// Background service for processing recurring transactions automatically
/// </summary>
public class RecurringTransactionBackgroundService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<RecurringTransactionBackgroundService> _logger;
    private readonly IConfiguration _configuration;
    private readonly TimeSpan _checkInterval;
    private int _consecutiveFailures = 0;

    public RecurringTransactionBackgroundService(
        IServiceProvider serviceProvider,
        ILogger<RecurringTransactionBackgroundService> logger,
        IConfiguration configuration)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
        _configuration = configuration;

        // Get check interval from configuration (default: 1 hour)
        var intervalMinutes = _configuration.GetValue<double>("RecurringTransactions:CheckIntervalMinutes", 60.0);
        _checkInterval = TimeSpan.FromMinutes(intervalMinutes);

        _logger.LogInformation("Recurring transaction background service initialized with {IntervalMinutes} minute check interval", intervalMinutes);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Recurring transaction background service starting");

        // Wait a bit on startup to let the application fully initialize
        await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessRecurringTransactionsAsync(stoppingToken);
                
                // Wait for the next check interval
                await Task.Delay(_checkInterval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                // Expected when shutting down
                break;
            }
            catch (Exception ex)
            {
                _consecutiveFailures++;
                _logger.LogError(ex, "Error in recurring transaction background service (failure #{ConsecutiveFailures})", _consecutiveFailures);
                
                // Exponential backoff: 5min, 10min, 20min, 40min, then back to normal interval
                var backoffMinutes = Math.Min(5 * Math.Pow(2, _consecutiveFailures - 1), 60);
                var delay = TimeSpan.FromMinutes(backoffMinutes);
                
                _logger.LogInformation("Backing off for {BackoffMinutes} minutes due to consecutive failures", backoffMinutes);
                await Task.Delay(delay, stoppingToken);
            }
        }

        _logger.LogInformation("Recurring transaction background service stopping");
    }

    private async Task ProcessRecurringTransactionsAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var scope = _serviceProvider.CreateScope();
            var recurringTransactionService = scope.ServiceProvider.GetRequiredService<IRecurringTransactionService>();

            _logger.LogDebug("Starting recurring transaction processing cycle");

            // Process due recurring transactions
            await ProcessDueTransactionsAsync(recurringTransactionService, cancellationToken);

            // Calculate next execution dates for active recurring transactions
            await CalculateNextExecutionDatesAsync(recurringTransactionService, cancellationToken);

            // Create pending executions for transactions requiring approval
            await CreatePendingExecutionsAsync(recurringTransactionService, cancellationToken);

            _consecutiveFailures = 0; // Reset failure counter on success
            _logger.LogDebug("Successfully completed recurring transaction processing cycle");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing recurring transactions in background service");
            throw; // Re-throw to trigger retry logic in ExecuteAsync
        }
    }

    private async Task ProcessDueTransactionsAsync(IRecurringTransactionService recurringTransactionService, CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogDebug("Processing due recurring transactions");
            await recurringTransactionService.ProcessDueRecurringTransactionsAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing due recurring transactions");
            throw;
        }
    }

    private async Task CalculateNextExecutionDatesAsync(IRecurringTransactionService recurringTransactionService, CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogDebug("Calculating next execution dates");
            await recurringTransactionService.CalculateNextExecutionDatesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calculating next execution dates");
            throw;
        }
    }

    private async Task CreatePendingExecutionsAsync(IRecurringTransactionService recurringTransactionService, CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogDebug("Creating pending executions for approval-required transactions");
            
            // This would create executions for transactions that need approval
            // Implementation would depend on the specific business logic
            // For now, this is handled within ProcessDueRecurringTransactionsAsync
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating pending executions");
            throw;
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Recurring transaction background service stop requested");
        await base.StopAsync(cancellationToken);
    }
}