using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Moq;
using VoxSpend.Core.Interfaces.AI;
using VoxSpend.Core.Interfaces.Voices;
using VoxSpend.Core.Services.AudioPipeline;
using VoxSpend.WebApi.Extensions;

namespace VoxSpend.Tests.Unit.AudioPipeline;

/// <summary>Scenario: switching the pipeline is a settings change only; a broken setting stops the app at startup.</summary>
[TestFixture]
public class AudioPipelineWiringTests
{
    private static IConfiguration Config(params (string Key, string? Value)[] values) =>
        new ConfigurationBuilder().AddInMemoryCollection(values.ToDictionary(v => v.Key, v => v.Value)).Build();

    [TestCase("legacy")]
    [TestCase("vertex_ai")]
    public void ResolvesThePipelineFromConfiguration(string provider)
    {
        var configuration = Config(("AUDIO_PIPELINE_PROVIDER", provider), ("VERTEX_AI_PROJECT_ID", "my-project"));
        var services = new ServiceCollection()
            .AddSingleton(Mock.Of<IUserAiService>())
            .AddSingleton(Mock.Of<IVoiceService>())
            .AddSingleton(Mock.Of<IAiServiceProvider>())
            .AddVoxSpendAudioPipeline(configuration);

        using var serviceProvider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        using var scope = serviceProvider.CreateScope();

        scope.ServiceProvider.GetRequiredService<IAudioPipelineService>().Should().BeOfType<AudioPipelineService>();
        scope.ServiceProvider.GetRequiredService<AudioPipelineOptions>().Provider.Should().Be(provider);
    }

    [Test]
    public void VertexWithoutAProject_FailsStartup()
    {
        var configuration = Config(
            ("ConnectionStrings:DefaultConnection", "Host=localhost"),
            ("JwtSettings:Secret", new string('x', 40)),
            ("AUDIO_PIPELINE_PROVIDER", "vertex_ai"));
        var environment = Mock.Of<IHostEnvironment>(e => e.EnvironmentName == Environments.Development);

        var act = () => configuration.ValidateVoxSpendConfiguration(environment);

        act.Should().Throw<InvalidOperationException>().WithMessage("*VERTEX_AI_PROJECT_ID*");
    }
}
