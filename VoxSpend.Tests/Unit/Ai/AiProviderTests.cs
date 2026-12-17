using System.Net;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Moq;
using VoxSpend.Core.Exceptions;
using VoxSpend.Core.Interfaces.AI;
using VoxSpend.Core.Services.Ai;
using VoxSpend.Core.Services.TransactionExtraction;
using VoxSpend.Tests.Unit.TransactionExtraction;

namespace VoxSpend.Tests.Unit.Ai;

/// <summary>Answers every request with a fixed reply and remembers what was sent.</summary>
internal sealed class StubHandler : HttpMessageHandler
{
    private readonly HttpStatusCode _status;
    private readonly string _reply;

    public StubHandler(string reply, HttpStatusCode status = HttpStatusCode.OK)
    {
        _reply = reply;
        _status = status;
    }

    public HttpRequestMessage? Request { get; private set; }
    public JsonElement Body { get; private set; }
    public int Calls { get; private set; }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Calls++;
        Request = request;
        Body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(cancellationToken)).RootElement.Clone();
        return new HttpResponseMessage(_status) { Content = new StringContent(_reply, Encoding.UTF8, "application/json") };
    }

    public string Header(string name) => Request!.Headers.GetValues(name).Single();
}

[TestFixture]
public class AiServiceProviderTests
{
    private static AiServiceProvider Provider(Dictionary<string, string?> settings)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var factory = new Mock<IHttpClientFactory>();
        factory.Setup(f => f.CreateClient(It.Is<string>(n => n.StartsWith(AiServiceProvider.HttpClientName, StringComparison.Ordinal))))
            .Returns(() => new HttpClient(new StubHandler("{}")));
        return new AiServiceProvider(factory.Object, configuration);
    }

    private static readonly Dictionary<string, string?> OpenRouterAndAnthropic = new()
    {
        ["AiSettings:DefaultProvider"] = "openrouter",
        ["AiSettings:OpenRouter:ApiKey"] = "sk-or-test",
        ["AiSettings:OpenRouter:ModelName"] = "google/gemini-2.5-flash",
        ["AiSettings:Anthropic:ApiKey"] = "sk-ant-test",
        ["AiSettings:OpenAI:ApiKey"] = "PLACEHOLDER_OPENAI_API_KEY",
        ["AiSettings:Gemini:ApiKey"] = "${GEMINI_API_KEY}",
    };

    [Test]
    public void NoProvider_GivesTheConfiguredDefault()
    {
        var ai = Provider(OpenRouterAndAnthropic).Get();

        ai.Should().BeOfType<OpenRouterService>();
        ai.Name.Should().Be("openrouter");
        ai.Model.Should().Be("google/gemini-2.5-flash");
    }

    [TestCase("anthropic", typeof(AnthropicService))]
    [TestCase(" Anthropic ", typeof(AnthropicService))]
    [TestCase("OPENROUTER", typeof(OpenRouterService))]
    public void ProviderName_IsCaseInsensitive(string name, Type expected)
    {
        Provider(OpenRouterAndAnthropic).Get(name).Should().BeOfType(expected);
    }

    [Test]
    public void MissingModelName_UsesTheProvidersDefaultModel()
    {
        Provider(OpenRouterAndAnthropic).Get("anthropic").Model.Should().Be(AiProviders.DefaultModel(AiProviders.Anthropic));
    }

    [TestCase("openai")]   // placeholder key
    [TestCase("gemini")]   // unexpanded ${...} key
    public void ProviderWithoutRealKey_IsNotSelectable(string name)
    {
        var act = () => Provider(OpenRouterAndAnthropic).Get(name);

        act.Should().Throw<AiProviderUnavailableException>().WithMessage($"*'{name}' is not configured*ApiKey*");
    }

    [Test]
    public void UnknownProvider_GetsAClearError()
    {
        var act = () => Provider(OpenRouterAndAnthropic).Get("deepseek");

        act.Should().Throw<AiProviderUnavailableException>().WithMessage("Unknown AI provider 'deepseek'*");
    }

    [Test]
    public void NoKeysAtAll_DoesNotFailAtStartup_OnlyWhenUsed()
    {
        var provider = Provider(new Dictionary<string, string?>());

        provider.GetAvailableProviders().Should().BeEmpty();
        provider.DefaultProvider.Should().Be("openrouter");
        provider.Invoking(p => p.Get()).Should().Throw<AiProviderUnavailableException>();
    }

    [Test]
    public void AvailableProviders_ListsOnlyProvidersWithKeys()
    {
        Provider(OpenRouterAndAnthropic).GetAvailableProviders().Should().BeEquivalentTo(new[]
        {
            new AiProviderInfo("openrouter", "google/gemini-2.5-flash"),
            new AiProviderInfo("anthropic", AiProviders.DefaultModel(AiProviders.Anthropic)),
        });
    }

    [Test]
    public void ModelOverride_IsRejectedUnlessTurnedOn()
    {
        var act = () => Provider(OpenRouterAndAnthropic).Get("openrouter", "openai/gpt-4.1");

        act.Should().Throw<AiProviderUnavailableException>().WithMessage("*AllowRequestModelOverride*");
    }

    [Test]
    public void ModelOverride_IsUsedWhenTurnedOn()
    {
        var settings = new Dictionary<string, string?>(OpenRouterAndAnthropic) { ["AiSettings:AllowRequestModelOverride"] = "true" };

        Provider(settings).Get("openrouter", "openai/gpt-4.1").Model.Should().Be("openai/gpt-4.1");
    }

    [TestCase("../../secrets")]
    [TestCase("gpt 4?x=1")]
    public void ModelOverride_WithOddCharacters_IsRejected(string model)
    {
        var settings = new Dictionary<string, string?>(OpenRouterAndAnthropic) { ["AiSettings:AllowRequestModelOverride"] = "true" };

        var act = () => Provider(settings).Get("openrouter", model);

        act.Should().Throw<AiProviderUnavailableException>().WithMessage("*not a valid model name*");
    }

    [Test]
    public void ProviderErrors_AreInvalidOperationExceptions_SoTheApiAnswers400()
    {
        new AiProviderUnavailableException("x").Should().BeAssignableTo<InvalidOperationException>();
    }
}

[TestFixture]
public class AiProviderMappingTests
{
    private const string ExtractionJson =
        "{\"transactions\":[{\"amount\":12,\"categoryId\":101,\"sourceText\":\"lunch 12\",\"confidence\":0.9}]}";

    private static IAiService Service(string provider, StubHandler handler, string? model = null) =>
        AiServiceProvider.Create(
            new AiProviderOptions(provider, "test-key", AiProviders.DefaultEndpoint(provider), model ?? AiProviders.DefaultModel(provider)),
            new HttpClient(handler));

    [Test]
    public async Task Anthropic_SendsMessagesRequest_AndReadsTextBlocks()
    {
        var reply = JsonSerializer.Serialize(new
        {
            content = new object[]
            {
                new { type = "thinking", thinking = "the user bought lunch" },
                new { type = "text", text = "```json\n" + ExtractionJson + "\n```" },
            },
        });
        var handler = new StubHandler(reply);

        var result = await Service("anthropic", handler, "claude-haiku-4-5")
            .ProcessAsync<ExtractionResponse>("lunch 12", "SYSTEM PROMPT", 0f, 4096);

        handler.Request!.RequestUri.Should().Be(new Uri("https://api.anthropic.com/v1/messages"));
        handler.Header("x-api-key").Should().Be("test-key");
        handler.Header("anthropic-version").Should().Be("2023-06-01");
        handler.Body.GetProperty("model").GetString().Should().Be("claude-haiku-4-5");
        handler.Body.GetProperty("system").GetString().Should().Be("SYSTEM PROMPT");
        handler.Body.GetProperty("max_tokens").GetInt32().Should().Be(4096);
        handler.Body.TryGetProperty("temperature", out _).Should().BeFalse("current Claude models reject sampling parameters");
        handler.Body.GetProperty("messages")[0].GetProperty("role").GetString().Should().Be("user");
        handler.Body.GetProperty("messages")[0].GetProperty("content").GetString().Should().Be("lunch 12");

        var item = result!.Transactions.Should().ContainSingle().Subject;
        item.Amount.Should().Be(12);
        item.SourceText.Should().Be("lunch 12");
        item.Confidence.Should().Be(0.9);
    }

    [Test]
    public async Task Gemini_CallsGenerateContent_AndSkipsThoughtParts()
    {
        var reply = JsonSerializer.Serialize(new
        {
            candidates = new[]
            {
                new
                {
                    content = new
                    {
                        parts = new object[]
                        {
                            new { text = "thinking about it", thought = true },
                            new { text = ExtractionJson },
                        },
                    },
                },
            },
        });
        var handler = new StubHandler(reply);

        var result = await Service("gemini", handler, "models/gemini-2.5-flash")
            .ProcessAsync<ExtractionResponse>("lunch 12", "SYSTEM PROMPT", 0f, 4096);

        handler.Request!.RequestUri.Should().Be(
            new Uri("https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash:generateContent"));
        handler.Header("x-goog-api-key").Should().Be("test-key");
        handler.Body.GetProperty("systemInstruction").GetProperty("parts")[0].GetProperty("text").GetString().Should().Be("SYSTEM PROMPT");
        handler.Body.GetProperty("contents")[0].GetProperty("parts")[0].GetProperty("text").GetString().Should().Be("lunch 12");
        handler.Body.GetProperty("generationConfig").GetProperty("maxOutputTokens").GetInt32().Should().Be(4096);

        result!.Transactions.Should().ContainSingle().Which.Amount.Should().Be(12);
    }

    [TestCase("openai", "max_completion_tokens", "https://api.openai.com/v1/chat/completions")]
    [TestCase("openrouter", "max_tokens", "https://openrouter.ai/api/v1/chat/completions")]
    public async Task ChatCompletions_SendsBearerKey_AndReadsFirstChoice(string provider, string maxTokensField, string url)
    {
        var reply = JsonSerializer.Serialize(new { choices = new[] { new { message = new { role = "assistant", content = ExtractionJson } } } });
        var handler = new StubHandler(reply);

        var result = await Service(provider, handler).ProcessAsync<ExtractionResponse>("lunch 12", "SYSTEM PROMPT", 0f, 4096);

        handler.Request!.RequestUri.Should().Be(new Uri(url));
        handler.Request.Headers.Authorization!.ToString().Should().Be("Bearer test-key");
        handler.Body.GetProperty(maxTokensField).GetInt32().Should().Be(4096);
        handler.Body.GetProperty("messages")[0].GetProperty("content").GetString().Should().Be("SYSTEM PROMPT");
        result!.Transactions.Should().ContainSingle().Which.Amount.Should().Be(12);
    }

    [Test]
    public async Task ProviderError_ReturnsNull_SoTheExtractorRetries()
    {
        var handler = new StubHandler("{\"error\":{\"message\":\"overloaded\"}}", HttpStatusCode.ServiceUnavailable);

        var result = await new TransactionExtractor(Service("anthropic", handler))
            .ExtractAsync("lunch 12", TestContexts.Friday());

        result.Should().BeEmpty();
        handler.Calls.Should().Be(2);
    }

    [Test]
    public async Task ProcessAsync_PropagatesCallerCancellation()
    {
        var handler = new StubHandler("{}");
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var act = () => Service("openrouter", handler)
            .ProcessAsync<ExtractionResponse>("lunch 12", "SYSTEM PROMPT", 0f, 4096, cts.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
        handler.Calls.Should().Be(0);
    }

    [Test]
    public void Provider_RoutesDefaultAndByokToSeparateHttpClientNames()
    {
        var requestedClients = new List<string>();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AiSettings:DefaultProvider"] = "openrouter",
                ["AiSettings:OpenRouter:ApiKey"] = "sk-or-test",
                ["AiSettings:AllowRequestModelOverride"] = "true",
            })
            .Build();
        var factory = new Mock<IHttpClientFactory>();
        factory.Setup(f => f.CreateClient(It.IsAny<string>()))
            .Callback<string>(name => requestedClients.Add(name))
            .Returns(() => new HttpClient(new StubHandler("{}")));
        var provider = new AiServiceProvider(factory.Object, configuration);

        provider.Get("openrouter");
        provider.GetWithKey("openrouter", "sk-user-key-1234", null);

        requestedClients.Should().Contain(AiServiceProvider.HttpClientNameFor("openrouter"));
        requestedClients.Should().Contain(AiServiceProvider.ByokHttpClientName);
    }

    [TestCase("gpt..4")]
    [TestCase("models/gemini/")]
    public void ModelOverride_WithTraversalOrTrailingSlash_IsRejected(string model)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AiSettings:DefaultProvider"] = "openrouter",
                ["AiSettings:OpenRouter:ApiKey"] = "sk-or-test",
                ["AiSettings:AllowRequestModelOverride"] = "true",
            })
            .Build();
        var factory = new Mock<IHttpClientFactory>();
        factory.Setup(f => f.CreateClient(It.IsAny<string>())).Returns(() => new HttpClient(new StubHandler("{}")));
        var provider = new AiServiceProvider(factory.Object, configuration);

        var act = () => provider.Get("openrouter", model);
        act.Should().Throw<AiProviderUnavailableException>().WithMessage("*not a valid model name*");
    }

    [Test]
    public async Task ProcessAsync_StripsThinkBlockAndProseBracketsBeforeJson()
    {
        var wrapped = "<think>let me inspect [1] item</think>\nNote [1]: " + ExtractionJson;
        var reply = JsonSerializer.Serialize(new { choices = new[] { new { message = new { role = "assistant", content = wrapped } } } });
        var handler = new StubHandler(reply);

        var result = await Service("openrouter", handler).ProcessAsync<ExtractionResponse>("lunch 12", "SYSTEM PROMPT", 0f, 4096);

        result!.Transactions.Should().ContainSingle().Which.Amount.Should().Be(12);
    }

    private static async Task<ExtractionResponse?> ExtractFromReply(string content)
    {
        var reply = JsonSerializer.Serialize(new { choices = new[] { new { message = new { role = "assistant", content } } } });
        return await Service("openrouter", new StubHandler(reply)).ProcessAsync<ExtractionResponse>("lunch 12", "SYSTEM PROMPT", 0f, 4096);
    }

    [Test]
    public async Task ProcessAsync_PlainCodeFence_IsStripped()
    {
        var result = await ExtractFromReply("```\n" + ExtractionJson + "\n```");

        result!.Transactions.Should().ContainSingle().Which.Amount.Should().Be(12);
    }

    [Test]
    public async Task ProcessAsync_BracketsAndEscapedQuotesInsideStrings_DoNotEndTheJsonEarly()
    {
        const string json = "{\"transactions\":[{\"amount\":12,\"categoryId\":101,\"sourceText\":\"he said \\\"[12} ok\\\"\",\"confidence\":0.9}]}";

        var result = await ExtractFromReply("Here you go: " + json + " Thanks!");

        result!.Transactions.Should().ContainSingle().Which.SourceText.Should().Be("he said \"[12} ok\"");
    }

    [TestCase("   ")]
    [TestCase("Sorry, I can't help with [that")]
    public async Task ProcessAsync_NoUsableJson_ReturnsNull(string content)
    {
        (await ExtractFromReply(content)).Should().BeNull();
    }

    [TestCase(HttpStatusCode.Unauthorized)]
    [TestCase(HttpStatusCode.Forbidden)]
    public async Task AuthError_ReturnsNull_WithoutReadingTheBody(HttpStatusCode status)
    {
        // Some providers echo the submitted key in 401/403 bodies; the service must not surface it
        var handler = new StubHandler("{\"error\":\"invalid key sk-secret-1234\"}", status);

        var result = await Service("openrouter", handler).ProcessAsync<ExtractionResponse>("lunch 12", "SYSTEM PROMPT", 0f, 4096);

        result.Should().BeNull();
        handler.Calls.Should().Be(1);
    }

    [Test]
    public async Task ProcessAsync_StringTarget_DoesNotCorruptTextWithJsonCleaning()
    {
        var rawAnswer = "{\"answer\": \"Cost [approx] $5\", \"chart\": \"none\"}";
        var reply = JsonSerializer.Serialize(new { choices = new[] { new { message = new { role = "assistant", content = rawAnswer } } } });
        var handler = new StubHandler(reply);

        var result = await Service("openrouter", handler).ProcessAsync<string>("question", "SYSTEM PROMPT", 0f, 500);

        result.Should().Be(rawAnswer);
    }
}
