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
            .Setup(p => p.ExtractFromSpeechAsync(It.IsAny<Stream>(), It.IsAny<Guid>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<AiSelection?>(), It.IsAny<int?>(), It.IsAny<string?>()))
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
        _processing.Verify(p => p.ExtractFromSpeechAsync(It.IsAny<Stream>(), _userId, expected, null, It.IsAny<AiSelection?>(), null, It.IsAny<string?>()), Times.Once);
    }

    [Test]
    public async Task VoiceToTransaction_PassesTheRecordingsContentType()
    {
        await _controller.ExtractTransactionDetails(Recording());

        // The direct-audio pipeline sends the MIME type to Gemini, so it must reach the service
        _processing.Verify(p => p.ExtractFromSpeechAsync(It.IsAny<Stream>(), _userId, null, null, It.IsAny<AiSelection?>(), null, "audio/webm"), Times.Once);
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
}
