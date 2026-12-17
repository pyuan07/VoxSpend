using FluentAssertions;
using Moq;
using VoxSpend.Core.Exceptions;
using VoxSpend.Core.Interfaces.AI;
using VoxSpend.Core.Interfaces.Voices;
using VoxSpend.Core.Services.Ai;
using VoxSpend.Core.Services.AudioPipeline;
using VoxSpend.Core.Services.TransactionExtraction;

namespace VoxSpend.Tests.Unit.AudioPipeline;

/// <summary>
/// Scenario: the operator picks legacy or vertex_ai. With vertex_ai, a user's own key is used first (their own Gemini
/// key goes straight to the Gemini API), else the server's Vertex AI project; failures fall back to legacy.
/// </summary>
[TestFixture]
public class AudioPipelineServiceTests
{
    private readonly Guid _userId = Guid.NewGuid();
    private const string Reply = """{"transcript": "lunch 12", "transactions": [{"description": "Lunch", "amount": 12, "type": "expense", "date": "2026-12-14", "categoryId": 1, "sourceText": "lunch 12", "confidence": 0.9}]}""";

    private Mock<IUserAiService> _userAi = null!;
    private Mock<IVoiceService> _voice = null!;
    private Mock<IAiService> _ai = null!;
    private Mock<IAiServiceProvider> _aiProviders = null!;
    private Mock<IGeminiAudioClientFactory> _gemini = null!;
    private Mock<IGeminiAudioClient> _vertexClient = null!;
    private Mock<IGeminiAudioClient> _userGeminiClient = null!;
    private List<AudioPipelineMetrics> _metrics = null!;
    private int _contextLoads;

    [SetUp]
    public void SetUp()
    {
        _userAi = new Mock<IUserAiService>();
        _voice = new Mock<IVoiceService>();
        _voice.Setup(v => v.ConvertSpeechToTextAsync(It.IsAny<Stream>(), It.IsAny<string?>()))
            .ReturnsAsync(SpeechTranscriptionResult.Succeeded("legacy lunch 12"));
        _ai = new Mock<IAiService>();
        _ai.SetupGet(a => a.Name).Returns("openrouter");
        _ai.SetupGet(a => a.Model).Returns("some-model");
        _ai.Setup(a => a.ProcessAsync<ExtractionResponse>(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<float>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ExtractionResponse { Transactions = { new ExtractedTransaction { Description = "Lunch", Amount = 12, Type = "expense", CategoryId = 1 } } });
        _userAi.Setup(u => u.GetAsync(_userId, It.IsAny<AiSelection?>())).ReturnsAsync(_ai.Object);
        _userAi.Setup(u => u.ResolveAsync(_userId, It.IsAny<AiSelection?>())).ReturnsAsync(new UserAiChoice("openrouter", null, null));

        _aiProviders = new Mock<IAiServiceProvider>();
        _aiProviders.Setup(p => p.DefaultModelFor(AiProviders.Gemini)).Returns("gemini-2.5-flash");
        _aiProviders.Setup(p => p.GetWithKey(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>())).Returns(_ai.Object);

        _vertexClient = Client("vertex", Reply);
        _userGeminiClient = Client("gemini_api", Reply);
        _gemini = new Mock<IGeminiAudioClientFactory>();
        _gemini.Setup(g => g.Vertex()).Returns(_vertexClient.Object);
        _gemini.Setup(g => g.WithApiKey(It.IsAny<string>(), It.IsAny<string>())).Returns(_userGeminiClient.Object);

        _metrics = new List<AudioPipelineMetrics>();
        _contextLoads = 0;
    }

    private static Mock<IGeminiAudioClient> Client(string backend, string reply)
    {
        var client = new Mock<IGeminiAudioClient>();
        client.SetupGet(c => c.Backend).Returns(backend);
        client.SetupGet(c => c.Model).Returns("gemini-2.5-flash");
        client.Setup(c => c.GenerateAsync(It.IsAny<byte[]>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GeminiAudioReply(reply, new TokenUsage(800, 90)));
        return client;
    }

    private AudioPipelineService Create(string provider = AudioPipelineOptions.VertexAi, bool fallback = true)
    {
        var telemetry = new Mock<IAudioPipelineTelemetry>();
        telemetry.Setup(t => t.Record(It.IsAny<AudioPipelineMetrics>())).Callback<AudioPipelineMetrics>(_metrics.Add);
        var options = new AudioPipelineOptions { Provider = provider, FallbackToLegacy = fallback, Vertex = new VertexAiOptions { ProjectId = "p" } };
        return new AudioPipelineService(_userAi.Object, _voice.Object, options, _aiProviders.Object, _gemini.Object, null, telemetry.Object);
    }

    private async Task<AudioExtractionResult> RunAsync(AudioPipelineService service, AiSelection? ai = null)
    {
        using var plan = await service.PlanAsync(_userId, ai);
        return await service.RunAsync(plan, new AudioInput(new byte[] { 1, 2, 3 }, "audio/ogg", null), () =>
        {
            _contextLoads++;
            return Task.FromResult(VertexAiAudioProcessorTests.TestContext());
        });
    }

    private void VertexFails() =>
        _vertexClient.Setup(c => c.GenerateAsync(It.IsAny<byte[]>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("boom", null, System.Net.HttpStatusCode.ServiceUnavailable));

    [Test]
    public async Task Legacy_TranscribesThenAsksTheUsersAi_AsBefore()
    {
        var result = await RunAsync(Create(AudioPipelineOptions.Legacy));

        result.Transcript.Should().Be("legacy lunch 12");
        result.Drafts.Should().ContainSingle();
        _userAi.Verify(u => u.ResolveAsync(It.IsAny<Guid>(), It.IsAny<AiSelection?>()), Times.Never);
        _gemini.VerifyNoOtherCalls();
        _metrics.Should().ContainSingle().Which.Should().BeEquivalentTo(new
        {
            Provider = "legacy", Model = "some-model", Success = true, AudioSizeBytes = 3, MimeType = "audio/ogg", IsFallback = false, DraftCount = 1,
            InputTokens = (int?)null,
        });
    }

    [Test]
    public async Task Vertex_NoUserKey_UsesTheServersVertexProject_WithoutSpeechToText()
    {
        var result = await RunAsync(Create());

        result.Transcript.Should().Be("lunch 12");
        _voice.VerifyNoOtherCalls();
        _ai.Verify(a => a.ProcessAsync<ExtractionResponse>(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<float>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
        _metrics.Should().ContainSingle().Which.Should().BeEquivalentTo(new
        {
            Provider = "vertex_ai", Backend = "vertex", KeyOwner = "server", Success = true, InputTokens = (int?)800, OutputTokens = (int?)90,
        });
    }

    [Test]
    public async Task Vertex_UsersOwnGeminiKey_GoesStraightToTheGeminiApiWithTheirKey()
    {
        _userAi.Setup(u => u.ResolveAsync(_userId, It.IsAny<AiSelection?>())).ReturnsAsync(new UserAiChoice("gemini", "AIza-user", null));

        await RunAsync(Create());

        _gemini.Verify(g => g.WithApiKey("AIza-user", "gemini-2.5-flash"), Times.Once);
        _gemini.Verify(g => g.Vertex(), Times.Never);
        _userGeminiClient.Verify(c => c.Dispose(), Times.Once, "a per-user client is disposed after the request");
        _metrics.Single().KeyOwner.Should().Be("user");
    }

    [Test]
    public async Task Vertex_UsersOwnGeminiKey_KeepsTheirModel()
    {
        _userAi.Setup(u => u.ResolveAsync(_userId, It.IsAny<AiSelection?>())).ReturnsAsync(new UserAiChoice("gemini", "AIza-user", "gemini-2.5-pro"));

        await RunAsync(Create());

        _gemini.Verify(g => g.WithApiKey("AIza-user", "gemini-2.5-pro"), Times.Once);
    }

    [Test]
    public async Task Vertex_UsersOwnKeyForAnotherProvider_UsesLegacyWithTheirKey()
    {
        _userAi.Setup(u => u.ResolveAsync(_userId, It.IsAny<AiSelection?>())).ReturnsAsync(new UserAiChoice("openai", "sk-user", "gpt-4.1-mini"));

        var result = await RunAsync(Create());

        result.Transcript.Should().Be("legacy lunch 12");
        _aiProviders.Verify(p => p.GetWithKey("openai", "sk-user", "gpt-4.1-mini"), Times.Once);
        _gemini.VerifyNoOtherCalls();
        _metrics.Single().Should().BeEquivalentTo(new { Provider = "legacy", KeyOwner = "user" });
    }

    [Test]
    public async Task Vertex_RequestPickedAnAiProvider_KeepsTheLegacyBehaviour()
    {
        var result = await RunAsync(Create(), new AiSelection("anthropic", null));

        result.Transcript.Should().Be("legacy lunch 12");
        _userAi.Verify(u => u.GetAsync(_userId, It.Is<AiSelection?>(s => s!.Provider == "anthropic")), Times.Once);
        _gemini.VerifyNoOtherCalls();
    }

    [Test]
    public async Task Vertex_ServerKeysOff_AndNoUserKey_FailsBeforeAnythingIsPaidFor()
    {
        _userAi.Setup(u => u.ResolveAsync(_userId, It.IsAny<AiSelection?>())).ThrowsAsync(new AiProviderUnavailableException("Add your own AI API key"));

        var act = () => Create().PlanAsync(_userId, null);

        await act.Should().ThrowAsync<AiProviderUnavailableException>();
        _gemini.VerifyNoOtherCalls();
    }

    [Test]
    public async Task Vertex_Fails_FallsBackToLegacy_AndRecordsBothAttempts()
    {
        VertexFails();

        var result = await RunAsync(Create());

        result.Transcript.Should().Be("legacy lunch 12");
        result.Drafts.Should().ContainSingle();
        _contextLoads.Should().Be(1, "the context is loaded once for both attempts");
        _metrics.Should().HaveCount(2);
        _metrics[0].Should().BeEquivalentTo(new { Provider = "vertex_ai", Success = false, ErrorType = "http_503", IsFallback = false });
        _metrics[1].Should().BeEquivalentTo(new { Provider = "legacy", Success = true, IsFallback = true, KeyOwner = "server" });
    }

    [Test]
    public async Task Vertex_Fails_FallbackOff_ReturnsASafeError()
    {
        VertexFails();

        var act = () => RunAsync(Create(fallback: false));

        await act.Should().ThrowAsync<AudioPipelineException>().WithMessage(VertexAiAudioProcessor.FailedMessage);
        _voice.VerifyNoOtherCalls();
    }

    [Test]
    public async Task Vertex_Fails_NoAiForTheFallback_ReportsTheOriginalFailure()
    {
        VertexFails();
        _userAi.Setup(u => u.GetAsync(_userId, It.IsAny<AiSelection?>())).ThrowsAsync(new AiProviderUnavailableException("AI isn't set up"));

        var act = () => RunAsync(Create());

        await act.Should().ThrowAsync<AudioPipelineException>().WithMessage(VertexAiAudioProcessor.FailedMessage);
    }

    [Test]
    public async Task Vertex_NoSpeech_DoesNotFallBack()
    {
        _vertexClient.Setup(c => c.GenerateAsync(It.IsAny<byte[]>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GeminiAudioReply("""{"transcript": "", "transactions": []}""", new TokenUsage(10, 2)));

        var act = () => RunAsync(Create());

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage(SpeechTranscriptionResult.NoSpeechMessage);
        _voice.VerifyNoOtherCalls();
        _metrics.Single().ErrorType.Should().Be("no_speech");
    }

    [Test]
    public void Vertex_WithoutTheGeminiFactory_IsAConfigurationError()
    {
        var act = () => new AudioPipelineService(_userAi.Object, _voice.Object, new AudioPipelineOptions { Provider = AudioPipelineOptions.VertexAi });

        act.Should().Throw<InvalidOperationException>();
    }
}
