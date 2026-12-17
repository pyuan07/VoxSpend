using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace VoxSpend.Core.Services.Ai
{
    /// <summary>
    /// Talks to any OpenAI-style <c>/chat/completions</c> endpoint (OpenAI itself, OpenRouter).
    /// </summary>
    public abstract class ChatCompletionsAiService : BaseAiService
    {
        protected ChatCompletionsAiService(HttpClient httpClient, AiProviderOptions options)
            : base(httpClient, options)
        {
        }

        /// <summary>Name of the reply-length field. OpenAI's newer models only accept <c>max_completion_tokens</c>.</summary>
        protected virtual string MaxTokensField => "max_tokens";

        protected virtual void AddHeaders(HttpRequestMessage request)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Options.ApiKey);
        }

        protected override async Task<string> GetModelResponseAsync(string inputText, string systemPrompt, float temperature, int maxTokens, CancellationToken cancellationToken = default)
        {
            var body = new Dictionary<string, object>
            {
                ["model"] = Options.ModelName,
                ["messages"] = new[]
                {
                    new { role = "system", content = systemPrompt },
                    new { role = "user", content = inputText }
                },
                ["temperature"] = temperature,
                [MaxTokensField] = maxTokens,
                ["stream"] = false,
            };

            using var reply = await PostJsonAsync(Options.Endpoint, body, AddHeaders, cancellationToken);
            return ReadReplyText(reply.RootElement);
        }

        /// <summary>Returns <c>choices[0].message.content</c>, which is either a string or a list of text parts.</summary>
        internal static string ReadReplyText(JsonElement root)
        {
            if (!root.TryGetProperty("choices", out var choices) || choices.ValueKind != JsonValueKind.Array || choices.GetArrayLength() == 0)
                return string.Empty;

            if (!choices[0].TryGetProperty("message", out var message) || !message.TryGetProperty("content", out var content))
                return string.Empty;

            if (content.ValueKind == JsonValueKind.String)
                return content.GetString()?.Trim() ?? string.Empty;

            if (content.ValueKind != JsonValueKind.Array)
                return string.Empty;

            var text = new StringBuilder();
            foreach (var part in content.EnumerateArray())
            {
                if (part.TryGetProperty("text", out var partText) && partText.ValueKind == JsonValueKind.String)
                    text.Append(partText.GetString());
            }
            return text.ToString().Trim();
        }
    }

    /// <summary>OpenAI's official API (<c>AiSettings:OpenAI</c>).</summary>
    public sealed class OpenAiService : ChatCompletionsAiService
    {
        public OpenAiService(HttpClient httpClient, AiProviderOptions options) : base(httpClient, options)
        {
        }

        protected override string MaxTokensField => "max_completion_tokens";
    }

    /// <summary>
    /// OpenRouter (<c>AiSettings:OpenRouter</c>): one API key, any model from openrouter.ai/models by name,
    /// e.g. <c>google/gemini-2.5-flash</c> or <c>anthropic/claude-haiku-4-5</c>.
    /// </summary>
    public sealed class OpenRouterService : ChatCompletionsAiService
    {
        public OpenRouterService(HttpClient httpClient, AiProviderOptions options) : base(httpClient, options)
        {
        }

        protected override void AddHeaders(HttpRequestMessage request)
        {
            base.AddHeaders(request);
            // Optional attribution headers shown on openrouter.ai
            if (!string.IsNullOrEmpty(Options.SiteUrl))
                request.Headers.TryAddWithoutValidation("HTTP-Referer", Options.SiteUrl);
            request.Headers.TryAddWithoutValidation("X-Title", Options.SiteName ?? "VoxSpend");
        }
    }
}
