using System.IO.Compression;
using System.Net;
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

    [Test]
    public async Task ConvertSpeechToText_MissingModelAndDownloadDisabled_FailsWithoutDownloading()
    {
        var modelsPath = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        var factory = new Mock<IHttpClientFactory>(MockBehavior.Strict);
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["VoiceSettings:ModelsBasePath"] = modelsPath,
                ["VoiceSettings:AllowModelDownload"] = "false",
            })
            .Build();
        try
        {
            var service = new VoskVoiceService(config, factory.Object);
            using var audio = new MemoryStream(new byte[] { 0x1A, 0x45, 0xDF, 0xA3, 0x01, 0x02 });

            var result = await service.ConvertSpeechToTextAsync(audio, "en");

            result.Status.Should().Be(SpeechTranscriptionStatus.Error);
            result.ErrorMessage.Should().Contain("missing or unavailable");
            factory.VerifyNoOtherCalls();
        }
        finally
        {
            Directory.Delete(modelsPath, recursive: true);
        }
    }

    /// <summary>Serves each URL from a table (anything else is a 404) and records what was asked for.</summary>
    private sealed class StubHandler(Func<string, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public List<string> Requested { get; } = new();

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requested.Add(request.RequestUri!.ToString());
            return Task.FromResult(respond(request.RequestUri!.ToString()));
        }
    }

    private static byte[] ModelZip(bool withFolder = true)
    {
        using var buffer = new MemoryStream();
        using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            var entry = zip.CreateEntry(withFolder ? "vosk-model-test/conf/model.conf" : "model.conf");
            using var writer = new StreamWriter(entry.Open());
            writer.Write("--sample-frequency=16000");
        }
        return buffer.ToArray();
    }

    private static (VoskVoiceService Service, StubHandler Handler, string ModelsPath) DownloadingService(Func<string, HttpResponseMessage> respond)
    {
        var modelsPath = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        var handler = new StubHandler(respond);
        var factory = new Mock<IHttpClientFactory>();
        factory.Setup(f => f.CreateClient("VoskDownload")).Returns(() => new HttpClient(handler, disposeHandler: false));
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["VoiceSettings:ModelsBasePath"] = modelsPath,
                ["VoiceSettings:AllowModelDownload"] = "true",
            })
            .Build();
        return (new VoskVoiceService(config, factory.Object), handler, modelsPath);
    }

    // Not audio: FFmpeg (installed or not) can't convert it, and it isn't a WAV file to fall back to
    private static MemoryStream NotAudio() => new(new byte[] { 0x1A, 0x45, 0xDF, 0xA3, 0x00, 0x01, 0x02, 0x03 });

    [Test]
    public async Task MissingModel_IsDownloadedAndInstalled_ThenUnconvertibleAudioFailsCleanly()
    {
        var (service, handler, modelsPath) = DownloadingService(_ =>
            new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(ModelZip()) });
        try
        {
            using var audio = NotAudio();

            var result = await service.ConvertSpeechToTextAsync(audio, "en");

            handler.Requested.Should().ContainSingle().Which.Should().Contain("vosk-model-en-us");
            File.Exists(Path.Combine(modelsPath, "en", "conf", "model.conf")).Should().BeTrue();
            // The archive and the extraction folder are removed; only the installed model stays
            Directory.GetFileSystemEntries(modelsPath).Should().ContainSingle().Which.Should().EndWith("en");
            result.Status.Should().Be(SpeechTranscriptionStatus.Error);
            result.ErrorMessage.Should().Be("Could not convert the recording for speech recognition.");
        }
        finally
        {
            Directory.Delete(modelsPath, recursive: true);
        }
    }

    [Test]
    public async Task InstalledModel_IsNotDownloadedAgain()
    {
        var (service, handler, modelsPath) = DownloadingService(_ =>
            new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(ModelZip()) });
        try
        {
            using (var first = NotAudio())
                await service.ConvertSpeechToTextAsync(first, "en");
            using (var second = NotAudio())
                await service.ConvertSpeechToTextAsync(second, "en");

            handler.Requested.Should().ContainSingle();
        }
        finally
        {
            Directory.Delete(modelsPath, recursive: true);
        }
    }

    [Test]
    public async Task DownloadFails_TriesTheSmallModel_ThenReportsTheFailure()
    {
        var (service, handler, modelsPath) = DownloadingService(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError));
        try
        {
            using var audio = NotAudio();

            var result = await service.ConvertSpeechToTextAsync(audio, "en");

            handler.Requested.Should().HaveCount(2);
            handler.Requested[1].Should().Contain("vosk-model-small-en-us");
            result.Status.Should().Be(SpeechTranscriptionStatus.Error);
            result.ErrorMessage.Should().Contain("could not be downloaded");
            Directory.GetFileSystemEntries(modelsPath).Should().BeEmpty();
        }
        finally
        {
            Directory.Delete(modelsPath, recursive: true);
        }
    }

    [Test]
    public async Task ArchiveWithoutAModelFolder_IsRejected()
    {
        var (service, _, modelsPath) = DownloadingService(_ =>
            new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(ModelZip(withFolder: false)) });
        try
        {
            using var audio = NotAudio();

            var result = await service.ConvertSpeechToTextAsync(audio, "en");

            result.Status.Should().Be(SpeechTranscriptionStatus.Error);
            Directory.Exists(Path.Combine(modelsPath, "en")).Should().BeFalse();
            Directory.GetFileSystemEntries(modelsPath).Should().BeEmpty();
        }
        finally
        {
            Directory.Delete(modelsPath, recursive: true);
        }
    }
}
