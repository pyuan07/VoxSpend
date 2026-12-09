using System.Net;
using System.Text;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Moq;
using VoxSpend.Core.Interfaces.Voices;
using VoxSpend.Core.Services.Voices;

namespace VoxSpend.Tests.Unit.Services;

[TestFixture]
public class DeepgramVoiceServiceTests
{
    private sealed class StubHandler : HttpMessageHandler
    {
        private readonly HttpStatusCode _status;
        private readonly string _body;
        public Uri? RequestUri { get; private set; }

        public StubHandler(HttpStatusCode status, string body) => (_status, _body) = (status, body);

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestUri = request.RequestUri;
            return Task.FromResult(new HttpResponseMessage(_status) { Content = new StringContent(_body) });
        }
    }

    private static DeepgramVoiceService CreateService(StubHandler handler)
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["DeepgramSettings:ApiKey"] = "test-key",
                ["DeepgramSettings:Endpoint"] = "https://deepgram.test/v1/listen"
            })
            .Build();
        var factory = new Mock<IHttpClientFactory>();
        factory.Setup(f => f.CreateClient(It.IsAny<string>())).Returns(() => new HttpClient(handler, disposeHandler: false));
        return new DeepgramVoiceService(config, factory.Object);
    }

    private static MemoryStream Audio() => new(Encoding.ASCII.GetBytes("RIFF0000WAVEfmt "));

    private const string TranscriptJson =
        "{\"results\":{\"channels\":[{\"alternatives\":[{\"transcript\":\"lunch 12 dollars\"}]}]}}";

    [TestCase(null, null)]
    [TestCase("", null)]
    [TestCase("AUTO", null)]
    [TestCase("en", "en-US")]
    [TestCase("tw", "zh-TW")]
    [TestCase("zh-CN", "zh-CN")]
    [TestCase("fr", "fr")]
    [TestCase("xx", "en-US")]
    public void ToDeepgramLanguage_MapsAppCodes(string? requested, string? expected)
    {
        DeepgramVoiceService.ToDeepgramLanguage(requested).Should().Be(expected);
    }

    [Test]
    public async Task ConvertSpeechToText_WithLanguage_SendsItAndReturnsTranscript()
    {
        var handler = new StubHandler(HttpStatusCode.OK, TranscriptJson);

        var result = await CreateService(handler).ConvertSpeechToTextAsync(Audio(), "tw");

        result.IsSuccess.Should().BeTrue();
        result.Transcript.Should().Be("lunch 12 dollars");
        handler.RequestUri!.Query.Should().Contain("language=zh-TW").And.NotContain("detect_language");
    }

    [Test]
    public async Task ConvertSpeechToText_WithoutLanguage_AsksDeepgramToDetectIt()
    {
        var handler = new StubHandler(HttpStatusCode.OK, TranscriptJson);

        await CreateService(handler).ConvertSpeechToTextAsync(Audio());

        handler.RequestUri!.Query.Should().Contain("detect_language=true").And.NotContain("language=en");
    }

    [Test]
    public async Task ConvertSpeechToText_UnexpectedResponse_Fails()
    {
        var result = await CreateService(new StubHandler(HttpStatusCode.OK, "{}")).ConvertSpeechToTextAsync(Audio(), "en");

        result.Status.Should().Be(SpeechTranscriptionStatus.Error);
    }

    [Test]
    public async Task ConvertSpeechToText_ApiError_Fails()
    {
        var result = await CreateService(new StubHandler(HttpStatusCode.Unauthorized, "nope")).ConvertSpeechToTextAsync(Audio(), "en");

        result.Status.Should().Be(SpeechTranscriptionStatus.Error);
        result.ErrorMessage.Should().Contain("Unauthorized");
    }

    [Test]
    public async Task ConvertSpeechToText_EmptyAudio_Fails()
    {
        var result = await CreateService(new StubHandler(HttpStatusCode.OK, TranscriptJson)).ConvertSpeechToTextAsync(new MemoryStream());

        result.Status.Should().Be(SpeechTranscriptionStatus.Error);
    }

    private sealed class ThrowingHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            throw new HttpRequestException("connect to 10.0.0.5:443 failed (internal-proxy.local)");
    }

    [Test]
    public async Task ConvertSpeechToText_NetworkFailure_ReturnsGenericMessageWithoutExceptionText()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["DeepgramSettings:ApiKey"] = "test-key" })
            .Build();
        var factory = new Mock<IHttpClientFactory>();
        factory.Setup(f => f.CreateClient(It.IsAny<string>())).Returns(() => new HttpClient(new ThrowingHandler()));

        var result = await new DeepgramVoiceService(config, factory.Object).ConvertSpeechToTextAsync(Audio(), "en");

        result.Status.Should().Be(SpeechTranscriptionStatus.Error);
        result.ErrorMessage.Should().Be(SpeechTranscriptionResult.UnexpectedErrorMessage);
    }
}
