using System.Security.Claims;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using VoxSpend.Core.DTOs;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Interfaces.AI;
using VoxSpend.Core.Interfaces.Voices;
using VoxSpend.WebApi.Controllers;
using VoxSpend.WebApi.Models.Common;

namespace VoxSpend.Tests.Unit.Controllers;

/// <summary>"auto" or no language reaches the speech services as null, so each applies its own default.</summary>
[TestFixture]
public class VoiceControllerTests
{
    private readonly Guid _userId = Guid.NewGuid();
    private Mock<IVoiceService> _voiceService = null!;
    private Mock<ITransactionProcessingService> _processing = null!;
    private VoiceController _controller = null!;

    [SetUp]
    public void SetUp()
    {
        _voiceService = new Mock<IVoiceService>();
        _voiceService
            .Setup(s => s.ConvertSpeechToTextAsync(It.IsAny<Stream>(), It.IsAny<string?>()))
            .ReturnsAsync(SpeechTranscriptionResult.Succeeded("coffee 5"));

        var provider = new Mock<IVoiceServiceProvider>();
        provider.Setup(p => p.GetService(It.IsAny<string?>())).Returns(_voiceService.Object);

        _processing = new Mock<ITransactionProcessingService>();
        _processing
            .Setup(p => p.ExtractFromSpeechAsync(It.IsAny<Stream>(), It.IsAny<Guid>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<AiSelection?>(), It.IsAny<int?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<CreateTransactionDto> { new() });

        _controller = new VoiceController(provider.Object, _processing.Object, Mock.Of<IAiServiceProvider>())
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, _userId.ToString()) }, "Test"))
                }
            }
        };
    }

    private static IFormFile Recording()
    {
        var bytes = new byte[] { 0x1A, 0x45, 0xDF, 0xA3 };
        return new FormFile(new MemoryStream(bytes), 0, bytes.Length, "audioFile", "voice.webm")
        {
            Headers = new HeaderDictionary(),
            ContentType = "audio/webm"
        };
    }

    [TestCase(null, null)]
    [TestCase("", null)]
    [TestCase("Auto", null)]
    [TestCase("tw", "tw")]
    public async Task Transcribe_PassesTheNormalizedLanguage(string? requested, string? expected)
    {
        var result = await _controller.Transcribe(Recording(), requested);

        // The transcript is the response data (a string would otherwise bind to the message-only overload)
        result.Should().BeOfType<OkObjectResult>()
            .Which.Value.Should().BeOfType<ApiResponse<string>>()
            .Which.Data.Should().Be("coffee 5");
        _voiceService.Verify(s => s.ConvertSpeechToTextAsync(It.IsAny<Stream>(), expected), Times.Once);
    }

    [TestCase("auto", null)]
    [TestCase("en", "en")]
    public async Task VoiceToTransaction_PassesTheNormalizedLanguage(string? requested, string? expected)
    {
        var result = await _controller.ExtractTransactionDetails(Recording(), requested);

        result.Should().BeOfType<OkObjectResult>();
        _processing.Verify(p => p.ExtractFromSpeechAsync(It.IsAny<Stream>(), _userId, expected, null, It.IsAny<AiSelection?>(), null, It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task VoiceToTransaction_PassesTheRecordingsContentType()
    {
        await _controller.ExtractTransactionDetails(Recording());

        // The direct-audio pipeline sends the MIME type to Gemini, so it must reach the service
        _processing.Verify(p => p.ExtractFromSpeechAsync(It.IsAny<Stream>(), _userId, null, null, It.IsAny<AiSelection?>(), null, "audio/webm", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task Transcribe_NoSpeech_ReturnsAnError()
    {
        _voiceService
            .Setup(s => s.ConvertSpeechToTextAsync(It.IsAny<Stream>(), It.IsAny<string?>()))
            .ReturnsAsync(SpeechTranscriptionResult.NoSpeechDetected());

        var result = await _controller.Transcribe(Recording());

        result.Should().NotBeOfType<OkObjectResult>();
    }

    [Test]
    public async Task Transcribe_TrimsWhitespaceAutoLanguageToNull()
    {
        var result = await _controller.Transcribe(Recording(), "  auto  ");

        result.Should().BeOfType<OkObjectResult>();
        _voiceService.Verify(s => s.ConvertSpeechToTextAsync(It.IsAny<Stream>(), null), Times.Once);
    }

    [TestCase("voice.webm", "audio/webm", "not-real-audio-bytes")]
    [TestCase("voice.wav", "audio/wav", "RIFF\0\0\0\0AVI ")]
    public async Task Transcribe_InvalidAudioMagicBytes_ReturnsBadRequest(string fileName, string contentType, string payload)
    {
        var bytes = System.Text.Encoding.ASCII.GetBytes(payload);
        var file = new FormFile(new MemoryStream(bytes), 0, bytes.Length, "audioFile", fileName)
        {
            Headers = new HeaderDictionary(),
            ContentType = contentType
        };

        var result = await _controller.Transcribe(file);

        result.Should().BeOfType<BadRequestObjectResult>();
        _voiceService.Verify(s => s.ConvertSpeechToTextAsync(It.IsAny<Stream>(), It.IsAny<string?>()), Times.Never);
    }

    [TestCase("voice.wav", "audio/wav", new byte[] { 0x52, 0x49, 0x46, 0x46, 0, 0, 0, 0, 0x57, 0x41, 0x56, 0x45 })]
    [TestCase("voice.ogg", "audio/ogg", new byte[] { 0x4F, 0x67, 0x67, 0x53, 0, 0 })]
    [TestCase("voice.flac", "audio/flac", new byte[] { 0x66, 0x4C, 0x61, 0x43, 0, 0 })]
    [TestCase("voice.mp3", "audio/mpeg", new byte[] { 0x49, 0x44, 0x33, 0x04, 0, 0 })]
    [TestCase("voice.mp3", "audio/mpeg", new byte[] { 0xFF, 0xFB, 0x90, 0x00 })]
    [TestCase("voice.mp4", "audio/mp4", new byte[] { 0, 0, 0, 0x18, 0x66, 0x74, 0x79, 0x70, 0x6D, 0x70, 0x34, 0x32 })]
    public async Task Transcribe_ValidContainerMagicBytes_Succeeds(string fileName, string contentType, byte[] bytes)
    {
        var file = new FormFile(new MemoryStream(bytes), 0, bytes.Length, "audioFile", fileName)
        {
            Headers = new HeaderDictionary(),
            ContentType = contentType
        };

        var result = await _controller.Transcribe(file);

        result.Should().BeOfType<OkObjectResult>();
    }

    [TestCase(new byte[] { 0xFF, 0xE8, 0x90, 0x00 })] // Reserved MPEG version (01)
    [TestCase(new byte[] { 0xFF, 0xF0, 0x90, 0x00 })] // Reserved Layer (00)
    [TestCase(new byte[] { 0xFF, 0xFB, 0xF0, 0x00 })] // Invalid Bitrate index (1111)
    [TestCase(new byte[] { 0xFF, 0xFB, 0x9C, 0x00 })] // Reserved Sample rate index (11)
    public async Task Transcribe_InvalidMpegFrameHeader_ReturnsBadRequest(byte[] bytes)
    {
        var file = new FormFile(new MemoryStream(bytes), 0, bytes.Length, "audioFile", "fake.mp3")
        {
            Headers = new HeaderDictionary(),
            ContentType = "audio/mpeg"
        };

        var result = await _controller.Transcribe(file);

        result.Should().BeOfType<BadRequestObjectResult>();
        _voiceService.Verify(s => s.ConvertSpeechToTextAsync(It.IsAny<Stream>(), It.IsAny<string?>()), Times.Never);
    }
}
