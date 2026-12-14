using System.Net;
using FluentAssertions;
using Moq;
using VoxSpend.Core.Interfaces.Voices;
using VoxSpend.Core.Services.AudioPipeline;
using VoxSpend.Core.Services.TransactionExtraction;
using VoxSpend.Data.Enums;

namespace VoxSpend.Tests.Unit.AudioPipeline;

/// <summary>
/// Scenario: the recording goes straight to Gemini, which answers with schema-bound JSON; the drafts must come out
/// exactly as the legacy pipeline would make them.
/// </summary>
[TestFixture]
public class VertexAiAudioProcessorTests
{
    private static readonly byte[] WebmBytes = { 0x1A, 0x45, 0xDF, 0xA3 };

    private Mock<IGeminiAudioClient> _client = null!;
    private ExtractionContext _context = null!;

    [SetUp]
    public void SetUp()
    {
        _client = new Mock<IGeminiAudioClient>();
        _client.SetupGet(c => c.Backend).Returns("vertex");
        _client.SetupGet(c => c.Model).Returns("gemini-2.5-flash");
        _context = TestContext();
    }

    internal static ExtractionContext TestContext() => new(
        new DateTimeOffset(2026, 12, 14, 18, 0, 0, TimeSpan.FromHours(8)),
        TimeZoneInfo.Utc,
        CurrencyCode.MYR,
        new[]
        {
            new CategoryOption(1, "Food", "Meals", TransactionType.Expense),
            new CategoryOption(2, "Transportation", "", TransactionType.Expense),
            new CategoryOption(9, "Other Expense", "", TransactionType.Expense),
        },
        new[] { new AccountOption(42, "Cash", true, CurrencyCode.MYR), new AccountOption(7, "Card", false, CurrencyCode.MYR) });

    private void Replies(string? json, TokenUsage? usage = null) =>
        _client.Setup(c => c.GenerateAsync(It.IsAny<byte[]>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GeminiAudioReply(json, usage ?? new TokenUsage(null, null)));

    private Task<AudioExtractionResult> Run(AudioInput audio, IAudioTranscoder? transcoder = null) =>
        new VertexAiAudioProcessor(_client.Object, transcoder).ExtractAsync(audio, () => Task.FromResult(_context));

    [Test]
    public async Task MapsTheReplyLikeTheLegacyPipeline()
    {
        Replies("""
            {"transcript": "昨天 lunch 12.50, 然后 Grab 回家 18 块", "transactions": [
              {"description": "Lunch", "amount": 12.5, "currency": null, "type": "expense", "date": "2026-12-13", "time": "12:30",
               "categoryId": 1, "accountId": 7, "notes": "", "sourceText": "lunch 12.50", "confidence": 0.95},
              {"description": "Grab 回家", "amount": "18", "currency": "块", "type": "expense", "date": "2026-12-13", "time": null,
               "categoryId": 999, "accountId": null, "notes": null, "sourceText": "Grab 回家 18 块", "confidence": 0.9}
            ]}
            """, new TokenUsage(1200, 180));

        var result = await Run(new AudioInput(new byte[] { 1 }, "audio/wav", null));

        result.Transcript.Should().Be("昨天 lunch 12.50, 然后 Grab 回家 18 块");
        result.Usage.Should().Be(new TokenUsage(1200, 180));
        result.Drafts.Should().HaveCount(2);
        result.Drafts[0].Should().BeEquivalentTo(new { Amount = 12.5m, CategoryId = 1, AccountId = 7, Currency = CurrencyCode.MYR, IsVoiceGenerated = true, ProcessedText = "lunch 12.50" });
        result.Drafts[1].CategoryId.Should().Be(9, "an unknown category falls back to Other, as in the legacy mapper");
        result.Drafts[1].AccountId.Should().Be(42);
    }

    [Test]
    public async Task SendsTheAudioInlineWithTheAudioPromptAndLanguageHint()
    {
        string? prompt = null;
        _client.Setup(c => c.GenerateAsync(It.IsAny<byte[]>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback<byte[], string, string, CancellationToken>((_, _, p, _) => prompt = p)
            .ReturnsAsync(new GeminiAudioReply("""{"transcript": "a", "transactions": []}""", new TokenUsage(1, 1)));

        await Run(new AudioInput(new byte[] { 9, 8 }, "audio/ogg", "tw"));

        _client.Verify(c => c.GenerateAsync(It.Is<byte[]>(b => b.SequenceEqual(new byte[] { 9, 8 })), "audio/ogg", It.IsAny<string>(), It.IsAny<CancellationToken>()));
        prompt.Should().Contain("Ignore background noise").And.Contain("filler words").And.Contain("\"transcript\"")
            .And.Contain("zh-TW").And.Contain("- 1: Food - Meals").And.Contain("- 42: Cash (MYR, default)");
    }

    [Test]
    public async Task WebmIsConvertedToFlacWhenPossible()
    {
        Replies("""{"transcript": "a", "transactions": []}""");
        var transcoder = new Mock<IAudioTranscoder>();
        transcoder.Setup(t => t.ToFlacAsync(It.IsAny<AudioInput>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((AudioInput a, CancellationToken _) => a with { Data = new byte[] { 5 }, MimeType = "audio/flac" });

        await Run(new AudioInput(WebmBytes, "audio/webm", null), transcoder.Object);

        _client.Verify(c => c.GenerateAsync(It.Is<byte[]>(b => b.Length == 1), "audio/flac", It.IsAny<string>(), It.IsAny<CancellationToken>()));
    }

    [Test]
    public async Task WebmIsSentAsRecordedWhenConversionFails_AndSupportedFormatsAreNeverConverted()
    {
        Replies("""{"transcript": "a", "transactions": []}""");
        var transcoder = new Mock<IAudioTranscoder>();
        transcoder.Setup(t => t.ToFlacAsync(It.IsAny<AudioInput>(), It.IsAny<CancellationToken>())).ReturnsAsync((AudioInput?)null);

        await Run(new AudioInput(WebmBytes, "audio/webm", null), transcoder.Object);
        await Run(new AudioInput(new byte[] { 1 }, "audio/mp3", null), transcoder.Object);

        _client.Verify(c => c.GenerateAsync(WebmBytes, "audio/webm", It.IsAny<string>(), It.IsAny<CancellationToken>()));
        transcoder.Verify(t => t.ToFlacAsync(It.Is<AudioInput>(a => a.MimeType == "audio/mp3"), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task NothingSaid_IsTheSameNoSpeechErrorAsLegacy()
    {
        Replies("""{"transcript": "  ", "transactions": []}""");

        var act = () => Run(new AudioInput(new byte[] { 1 }, "audio/wav", null));

        (await act.Should().ThrowAsync<InvalidOperationException>().WithMessage(SpeechTranscriptionResult.NoSpeechMessage))
            .Which.Should().NotBeOfType<AudioPipelineException>("silence is not a failure to fall back from");
    }

    [Test]
    public async Task SpeechWithoutTransactions_ReturnsNoDrafts()
    {
        Replies("""{"transcript": "hello there", "transactions": []}""");

        var result = await Run(new AudioInput(new byte[] { 1 }, "audio/wav", null));

        result.Drafts.Should().BeEmpty();
        result.Transcript.Should().Be("hello there");
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("{not json")]
    public async Task InvalidReply_IsAPipelineFailure(string? json)
    {
        Replies(json);

        var act = () => Run(new AudioInput(new byte[] { 1 }, "audio/wav", null));

        (await act.Should().ThrowAsync<AudioPipelineException>()).Which.ErrorType.Should().Be("invalid_json");
    }

    [Test]
    public async Task ProviderError_IsAPipelineFailureWithASafeMessage()
    {
        _client.Setup(c => c.GenerateAsync(It.IsAny<byte[]>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("quota exceeded for project my-secret-project", null, HttpStatusCode.TooManyRequests));

        var act = () => Run(new AudioInput(new byte[] { 1 }, "audio/wav", null));

        var error = (await act.Should().ThrowAsync<AudioPipelineException>()).Which;
        error.ErrorType.Should().Be("http_429");
        error.Message.Should().Be(VertexAiAudioProcessor.FailedMessage);
    }

    [Test]
    public void TextPromptIsUnchangedByTheAudioOption()
    {
        var text = TransactionExtractionPrompt.Build(_context);

        text.Should().Be(TransactionExtractionPrompt.Build(_context, fromAudio: false));
        text.Should().Contain("Speech-to-text may have small errors").And.NotContain("transcript");
    }

    [Test]
    public void RequestUsesNativeJsonOutputWithTheTranscriptFirst()
    {
        var config = GoogleGenAiAudioClient.BuildConfig("prompt", thinkingBudget: 0);

        config.ResponseMimeType.Should().Be("application/json");
        config.Temperature.Should().Be(0f);
        config.ThinkingConfig!.ThinkingBudget.Should().Be(0);
        config.ResponseSchema!.PropertyOrdering.Should().Equal("transcript", "transactions");
        var item = config.ResponseSchema.Properties!["transactions"].Items!;
        item.Properties!.Keys.Should().BeEquivalentTo(typeof(ExtractedTransaction).GetProperties().Select(p => char.ToLowerInvariant(p.Name[0]) + p.Name[1..]),
            "the schema must ask for every field the mapper reads");
        item.Required.Should().Contain(new[] { "amount", "type", "date" });
        GoogleGenAiAudioClient.BuildConfig("prompt", thinkingBudget: null).ThinkingConfig.Should().BeNull();
    }

    [Test]
    public async Task NoGoogleCredentials_IsAnAuthFailureThatCanFallBack_WithoutLeakingSettings()
    {
        // What the SDK throws when Application Default Credentials are missing
        _client.Setup(c => c.GenerateAsync(It.IsAny<byte[]>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ArgumentException("Failed to get application default credentials. Please ensure credentials are set up correctly"));

        var act = () => Run(new AudioInput(new byte[] { 1 }, "audio/wav", null));

        var error = (await act.Should().ThrowAsync<AudioPipelineException>()).Which;
        error.ErrorType.Should().Be("auth");
        error.Message.Should().NotContain("credentials");
    }

    [Test]
    public void VertexClientIsNotBuiltUntilTheFirstCall()
    {
        // Building the Vertex SDK client loads credentials and throws without them; startup and planning must not
        using var factory = new GoogleGenAiAudioClientFactory(new AudioPipelineOptions
        {
            Provider = AudioPipelineOptions.VertexAi,
            Vertex = new VertexAiOptions { ProjectId = "p", Model = "gemini-2.5-flash" },
        });

        var client = factory.Vertex();

        client.Backend.Should().Be("vertex");
        client.Model.Should().Be("gemini-2.5-flash");
        factory.Vertex().Should().BeSameAs(client, "one Vertex client is shared");
        using var userClient = factory.WithApiKey("AIza-user", "gemini-2.5-pro");
        userClient.Backend.Should().Be("gemini_api");
    }
}
