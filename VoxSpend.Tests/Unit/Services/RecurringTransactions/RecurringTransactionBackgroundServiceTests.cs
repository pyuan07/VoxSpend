using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Services;

namespace VoxSpend.Tests.Unit.Services.RecurringTransactions;

[TestFixture]
public class RecurringTransactionBackgroundServiceTests
{
    [Test]
    public async Task StopAsync_WhenCancelledDuringStartupDelay_ExitsCleanlyWithoutThrowing()
    {
        var recurring = new Mock<IRecurringTransactionService>();
        var services = new ServiceCollection()
            .AddSingleton(recurring.Object)
            .BuildServiceProvider();
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["RecurringTransactions:CheckIntervalMinutes"] = "0" })
            .Build();

        var worker = new RecurringTransactionBackgroundService(
            services,
            NullLogger<RecurringTransactionBackgroundService>.Instance,
            config);

        using var cts = new CancellationTokenSource();
        await worker.StartAsync(cts.Token);
        await cts.CancelAsync();

        var act = () => worker.StopAsync(CancellationToken.None);
        await act.Should().NotThrowAsync();
        recurring.Verify(r => r.ProcessDueRecurringTransactionsAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
