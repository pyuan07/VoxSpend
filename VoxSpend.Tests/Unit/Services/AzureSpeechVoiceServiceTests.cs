using System.Net;
using System.Text;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Moq;
using VoxSpend.Core.Interfaces.Voices;
using VoxSpend.Core.Services.Voices;

namespace VoxSpend.Tests.Unit.Services;

[TestFixture]
public class AzureSpeechVoiceServiceTests
{
    private string _input = null!;
    private string _transcoded = null!;

    [SetUp]
    public void SetUp()
    {
        var name = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        _input = name + ".audio";
        _transcoded = name + ".wav";
    }

    [TearDown]
    public void TearDown()
    {
        File.Delete(_input);
        File.Delete(_transcoded);
    }

    [Test]
    public void ChooseAudioToSend_PrefersTheTranscodedWav()
    {
        File.WriteAllBytes(_input, new byte[] { 0x1A, 0x45, 0xDF, 0xA3 });
        File.WriteAllBytes(_transcoded, Encoding.ASCII.GetBytes("RIFF0000WAVE"));

        AzureSpeechVoiceService.ChooseAudioToSend(_input, _transcoded)
            .Should().Be((_transcoded, "audio/wav; codecs=audio/pcm; samplerate=16000"));
    }

    [Test]
    public void ChooseAudioToSend_WithoutTranscoding_SendsAcceptedFormatsAsRecorded()
    {
        File.WriteAllBytes(_input, Encoding.ASCII.GetBytes("OggS\0\x02rest"));
        File.WriteAllBytes(_transcoded, Array.Empty<byte>());

        AzureSpeechVoiceService.ChooseAudioToSend(_input, _transcoded)
            .Should().Be((_input, "audio/ogg; codecs=opus"));
    }

    [Test]
    public void ChooseAudioToSend_WithoutTranscoding_RejectsWebM()
    {
        File.WriteAllBytes(_input, new byte[] { 0x1A, 0x45, 0xDF, 0xA3, 0x9F, 0x42, 0x86, 0x81, 0x01, 0x42, 0xF7, 0x81 });

        AzureSpeechVoiceService.ChooseAudioToSend(_input, _transcoded).Should().BeNull();
    }

    [Test]
    public void ParseRecognitionResponse_Success_ReturnsTheText()
    {
        var result = AzureSpeechVoiceService.ParseRecognitionResponse("{\"RecognitionStatus\":\"Success\",\"DisplayText\":\"Coffee 5 dollars.\"}");

        result.IsSuccess.Should().BeTrue();
        result.Transcript.Should().Be("Coffee 5 dollars.");
    }

    [Test]
    public void ParseRecognitionResponse_NoMatch_IsNoSpeech()
    {
        AzureSpeechVoiceService.ParseRecognitionResponse("{\"RecognitionStatus\":\"NoMatch\"}")
            .Status.Should().Be(SpeechTranscriptionStatus.NoSpeech);
    }

    [Test]
    public void ParseRecognitionResponse_UnknownShape_Fails()
    {
        AzureSpeechVoiceService.ParseRecognitionResponse("{}").Status.Should().Be(SpeechTranscriptionStatus.Error);
    }

    private static AzureSpeechVoiceService CreateService(string key) =>
        new(new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["AzureSpeechSettings:SubscriptionKey"] = key,
                    ["AzureSpeechSettings:Region"] = "southeastasia"
                })
                .Build(),
            Mock.Of<IHttpClientFactory>());

    [Test]
    public async Task ConvertSpeechToText_EmptyAudio_Fails()
    {
        var result = await CreateService("test-key").ConvertSpeechToTextAsync(new MemoryStream(), "en");

        result.Status.Should().Be(SpeechTranscriptionStatus.Error);
    }

    [TestCase("")]
    [TestCase("PLACEHOLDER_AZURE_SPEECH_KEY")]
    public async Task ConvertSpeechToText_NotConfigured_Fails(string key)
    {
        var result = await CreateService(key).ConvertSpeechToTextAsync(new MemoryStream(new byte[] { 1, 2, 3 }));

        result.ErrorMessage.Should().Contain("not configured");
    }

    private sealed class StubHandler : HttpMessageHandler
    {
        private readonly HttpStatusCode _status;
        private readonly string _body;
        public HttpRequestMessage? Request { get; private set; }

        public StubHandler(HttpStatusCode status, string body) => (_status, _body) = (status, body);

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = request;
            return Task.FromResult(new HttpResponseMessage(_status) { Content = new StringContent(_body) });
        }
    }

    /// <summary>A valid 16 kHz mono PCM WAV with a short silence, accepted with or without FFmpeg.</summary>
    private static MemoryStream SilentWav()
    {
        const int sampleRate = 16000, samples = 1600;
        var stream = new MemoryStream();
        using (var w = new BinaryWriter(stream, Encoding.ASCII, leaveOpen: true))
        {
            w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + samples * 2); w.Write(Encoding.ASCII.GetBytes("WAVE"));
            w.Write(Encoding.ASCII.GetBytes("fmt ")); w.Write(16); w.Write((short)1); w.Write((short)1);
            w.Write(sampleRate); w.Write(sampleRate * 2); w.Write((short)2); w.Write((short)16);
            w.Write(Encoding.ASCII.GetBytes("data")); w.Write(samples * 2); w.Write(new byte[samples * 2]);
        }
        stream.Position = 0;
        return stream;
    }

    private static AzureSpeechVoiceService CreateService(StubHandler handler)
    {
        var factory = new Mock<IHttpClientFactory>();
        factory.Setup(f => f.CreateClient(It.IsAny<string>())).Returns(() => new HttpClient(handler, disposeHandler: false));
        return new AzureSpeechVoiceService(
            new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["AzureSpeechSettings:SubscriptionKey"] = "test-key",
                    ["AzureSpeechSettings:Region"] = "southeastasia"
                })
                .Build(),
            factory.Object);
    }

    [Test]
    public async Task ConvertSpeechToText_SendsWavAndReturnsTheText()
    {
        var handler = new StubHandler(HttpStatusCode.OK, "{\"RecognitionStatus\":\"Success\",\"DisplayText\":\"Taxi 20.\"}");

        var result = await CreateService(handler).ConvertSpeechToTextAsync(SilentWav(), "tw");

        result.Transcript.Should().Be("Taxi 20.");
        handler.Request!.RequestUri!.Query.Should().Contain("language=zh-TW");
        handler.Request.Content!.Headers.GetValues("Content-Type").Single().Should().StartWith("audio/wav");
    }

    [Test]
    public async Task ConvertSpeechToText_ApiError_Fails()
    {
        var result = await CreateService(new StubHandler(HttpStatusCode.Forbidden, "denied")).ConvertSpeechToTextAsync(SilentWav(), "en");

        result.Status.Should().Be(SpeechTranscriptionStatus.Error);
        result.ErrorMessage.Should().Contain("Forbidden");
    }
}
