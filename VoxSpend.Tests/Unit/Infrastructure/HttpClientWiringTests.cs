using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VoxSpend.Core.Interfaces.Voices;
using VoxSpend.Core.Services.Ai;
using VoxSpend.WebApi.Extensions;

namespace VoxSpend.Tests.Unit.Infrastructure;

/// <summary>
/// Scenario: each AI provider (and users' own keys) gets its own HTTP client, so one provider's outage or rate
/// limiting can't trip the circuit breaker for the others; the voice provider is resolved lazily from configuration.
/// </summary>
[TestFixture]
public class HttpClientWiringTests
{
    private static IConfiguration Config(params (string Key, string? Value)[] values) =>
        new ConfigurationBuilder().AddInMemoryCollection(values.ToDictionary(v => v.Key, v => v.Value)).Build();

    [Test]
    public void EveryAiProvider_AndUsersOwnKeys_HaveSeparateConfiguredClients()
    {
        var configuration = Config(("AiSettings:AttemptTimeoutSeconds", "30"));
        using var provider = new ServiceCollection()
            .AddLogging()
            .AddSingleton(configuration)
            .AddVoxSpendApplicationServices(configuration)
            .BuildServiceProvider();
        var factory = provider.GetRequiredService<IHttpClientFactory>();

        foreach (var name in AiProviders.All)
        {
            using var client = factory.CreateClient(AiServiceProvider.HttpClientNameFor(name));
            // Timeouts are per attempt / total in the resilience handler, not on the client
            client.Timeout.Should().Be(Timeout.InfiniteTimeSpan);
            client.DefaultRequestHeaders.UserAgent.ToString().Should().Be("VoxSpend/1.0");
        }

        using var byok = factory.CreateClient(AiServiceProvider.ByokHttpClientName);
        byok.Timeout.Should().Be(TimeSpan.FromSeconds(30));
        byok.DefaultRequestHeaders.UserAgent.ToString().Should().Be("VoxSpend/1.0");
    }

    [Test]
    public void VoiceClients_AndTheVoiceServiceProvider_Resolve()
    {
        var configuration = Config(("VoiceSettings:DefaultProvider", "azure"));
        using var provider = new ServiceCollection()
            .AddLogging()
            .AddSingleton(configuration)
            .AddVoxSpendVoiceServices(configuration)
            .BuildServiceProvider();
        using var scope = provider.CreateScope();

        using var azure = scope.ServiceProvider.GetRequiredService<IHttpClientFactory>().CreateClient("AzureSpeech");
        azure.Timeout.Should().Be(TimeSpan.FromMinutes(2));
        scope.ServiceProvider.GetRequiredService<IVoiceServiceProvider>().Should().NotBeNull();
    }
}
