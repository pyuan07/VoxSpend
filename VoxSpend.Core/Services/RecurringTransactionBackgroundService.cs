using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using VoxSpend.Core.Interfaces;

namespace VoxSpend.Core.Services;

/// <summary>
/// Periodically generates due recurring transactions. Safe to run on several instances at once:
/// <see cref="RecurringTransactionService"/> never generates the same occurrence twice.
/// </summary>
public class RecurringTransactionBackgroundService : BackgroundService
{
    private static readonly TimeSpan StartupDelay = TimeSpan.FromSeconds(30);

    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<RecurringTransactionBackgroundService> _logger;
    private readonly TimeSpan _checkInterval;
    private int _consecutiveFailures;

    public RecurringTransactionBackgroundService(
        IServiceProvider serviceProvider,
        ILogger<RecurringTransactionBackgroundService> logger,
        IConfiguration configuration)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;

        var intervalMinutes = configuration.GetValue("RecurringTransactions:CheckIntervalMinutes", 15.0);
        _checkInterval = TimeSpan.FromMinutes(Math.Max(1.0, intervalMinutes));
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Recurring transaction background service starting (interval {Interval})", _checkInterval);

        try
        {
            // Let the application (and migrations) finish starting first.
            await Task.Delay(StartupDelay, stoppingToken);

            while (!stoppingToken.IsCancellationRequested)
            {
                var delay = _checkInterval;
                try
                {
                    using var scope = _serviceProvider.CreateScope();
                    var service = scope.ServiceProvider.GetRequiredService<IRecurringTransactionService>();
                    await service.ProcessDueRecurringTransactionsAsync(stoppingToken);
                    _consecutiveFailures = 0;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _consecutiveFailures++;
                    _logger.LogError(ex, "Recurring transaction processing failed (failure #{Failures})", _consecutiveFailures);
                    // Back off a little, but never longer than the normal interval.
                    var backoff = TimeSpan.FromMinutes(_consecutiveFailures == 1 ? 2 : 5);
                    delay = backoff < _checkInterval ? backoff : _checkInterval;
                }

                await Task.Delay(delay, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Normal shutdown.
        }

        _logger.LogInformation("Recurring transaction background service stopping");
    }
}
