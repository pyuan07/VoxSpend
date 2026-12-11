using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Moq;
using VoxSpend.Core.Interfaces.Voices;
using VoxSpend.Core.Services.Voices;

namespace VoxSpend.Tests.Unit.Services;

[TestFixture]
public class DeepgramVoiceServiceHardeningTests
{
    [Test]
    public async Task ConvertSpeechToText_WhenApiKeyNotConfigured_DoesNotCrashCtorAndReturnsFailedResult()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["VoiceSettings:Deepgram:ApiKey"] = "",
                ["VoiceSettings:DefaultLanguage"] = "  en-US  ",
            })
            .Build();
        var factory = new Mock<IHttpClientFactory>(MockBehavior.Strict);

        var service = new DeepgramVoiceService(config, factory.Object);
        using var audio = new MemoryStream(new byte[] { 0x1A, 0x45, 0xDF, 0xA3 });

        var result = await service.ConvertSpeechToTextAsync(audio, "   ");

        result.Status.Should().Be(SpeechTranscriptionStatus.Error);
        result.ErrorMessage.Should().Contain("configured");
        factory.VerifyNoOtherCalls();
    }
}
