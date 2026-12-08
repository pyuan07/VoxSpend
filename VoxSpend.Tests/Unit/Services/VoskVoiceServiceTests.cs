using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Moq;
using VoxSpend.Core.Interfaces.Voices;
using VoxSpend.Core.Services.Voices;

namespace VoxSpend.Tests.Unit.Services;

[TestFixture]
public class VoskVoiceServiceTests
{
    [TestCase("small", "en", "small")]
    [TestCase("SMALL", "en", "small")]
    [TestCase("en", "cn", "en")]
    [TestCase(null, "cn", "cn")]
    [TestCase("tw", "en", "cn")]
    [TestCase(null, "tw", "cn")]
    public void ResolveModelLanguage_PicksTheModelFolder(string? requested, string defaultLanguage, string expected)
    {
        VoskVoiceService.ResolveModelLanguage(requested, defaultLanguage).Should().Be(expected);
    }

    [Test]
    public async Task ConvertSpeechToText_Failure_ReturnsGenericMessageWithoutExceptionText()
    {
        var modelsPath = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["VoiceSettings:ModelsBasePath"] = modelsPath })
            .Build();
        try
        {
            var service = new VoskVoiceService(config, Mock.Of<IHttpClientFactory>());

            // Empty audio throws inside the service; the client gets the generic message, not the exception's
            var result = await service.ConvertSpeechToTextAsync(new MemoryStream(), "en");

            result.Status.Should().Be(SpeechTranscriptionStatus.Error);
            result.ErrorMessage.Should().Be(SpeechTranscriptionResult.UnexpectedErrorMessage);
        }
        finally
        {
            Directory.Delete(modelsPath, recursive: true);
        }
    }
}
