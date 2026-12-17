using System.Runtime.CompilerServices;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using VoxSpend.Core.Services.Voices;

namespace VoxSpend.Tests.Unit.Services;

/// <summary>
/// Scenario: a voice request may name a provider. The provider picks that service, falls back to the configured
/// default when none is named, and rejects unknown names (VoiceController turns that into a 400).
/// </summary>
[TestFixture]
public class VoiceServiceProviderTests
{
    // Only identity matters here; skip the constructors, which read API keys and model paths.
    private readonly VoskVoiceService _vosk = (VoskVoiceService)RuntimeHelpers.GetUninitializedObject(typeof(VoskVoiceService));
    private readonly DeepgramVoiceService _deepgram = (DeepgramVoiceService)RuntimeHelpers.GetUninitializedObject(typeof(DeepgramVoiceService));
    private readonly AzureSpeechVoiceService _azure = (AzureSpeechVoiceService)RuntimeHelpers.GetUninitializedObject(typeof(AzureSpeechVoiceService));

    private VoiceServiceProvider Create(string? defaultProvider)
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["VoiceSettings:DefaultProvider"] = defaultProvider })
            .Build();
        return new VoiceServiceProvider(config, _vosk, _deepgram, _azure);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public void GetService_NoName_ReturnsConfiguredDefault(string? name)
    {
        Create("azure").GetService(name).Should().BeSameAs(_azure);
    }

    [TestCase("deepgram")]
    [TestCase("DeepGram")]
    [TestCase(" deepgram ")]
    public void GetService_KnownName_IsCaseInsensitiveAndTrimmed(string name)
    {
        Create("vosk").GetService(name).Should().BeSameAs(_deepgram);
    }

    [Test]
    public void GetService_UnknownName_Throws()
    {
        var act = () => Create("vosk").GetService("whisper");

        act.Should().Throw<ArgumentException>().WithMessage("*whisper*");
    }

    [Test]
    public void InvalidConfiguredDefault_FallsBackToVosk()
    {
        Create("nope").GetService().Should().BeSameAs(_vosk);
    }

    [Test]
    public void LazyProvider_WithEnableVoskFalseAndNoCloudKeys_ExcludesUnconfiguredProviders()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["VoiceSettings:DefaultProvider"] = "azure",
                ["VoiceSettings:EnableVosk"] = "false",
                ["DeepgramSettings:ApiKey"] = "dg-key",
            })
            .Build();
        var sp = new Moq.Mock<IServiceProvider>(Moq.MockBehavior.Strict);
        var provider = new VoiceServiceProvider(config, sp.Object);

        var act = () => provider.GetService("vosk");
        act.Should().Throw<ArgumentException>();
        sp.VerifyNoOtherCalls();
    }

    [Test]
    public void LazyProvider_WithPlaceholderCloudKeys_ExcludesUnconfiguredCloudProviders()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["VoiceSettings:DefaultProvider"] = "azure",
                ["AzureSpeechSettings:SubscriptionKey"] = "PLACEHOLDER_AZURE_SPEECH_KEY",
                ["AzureSpeechSettings:Region"] = "southeastasia",
                ["DeepgramSettings:ApiKey"] = "${DEEPGRAM_API_KEY}",
            })
            .Build();
        var sp = new Moq.Mock<IServiceProvider>(Moq.MockBehavior.Strict);
        var provider = new VoiceServiceProvider(config, sp.Object);

        provider.GetAvailableServices().Should().Equal("vosk");
        provider.CurrentServiceName.Should().Be("vosk");
        sp.VerifyNoOtherCalls();
    }
}
