using System.Text;
using System.Text.Json;

namespace VoxSpend.Core.Services.Ai
{
    /// <summary>Anthropic's official Messages API (<c>AiSettings:Anthropic</c>).</summary>
    public sealed class AnthropicService : BaseAiService
    {
        private const string ApiVersion = "2023-06-01";

        public AnthropicService(HttpClient httpClient, AiProviderOptions options) : base(httpClient, options)
        {
        }

        /// <remarks>
        /// <paramref name="temperature"/> is not sent: current Claude models (including the default Haiku 5.5)
        /// reject non-default sampling parameters with a 400.
        /// </remarks>
        protected override async Task<string> GetModelResponseAsync(string inputText, string systemPrompt, float temperature, int maxTokens, CancellationToken cancellationToken = default)
        {
            var body = new
            {
                model = Options.ModelName,
                system = systemPrompt,
                messages = new[] { new { role = "user", content = inputText } },
                max_tokens = maxTokens,
            };

            using var reply = await PostJsonAsync(Options.Endpoint, body, request =>
            {
                request.Headers.TryAddWithoutValidation("x-api-key", Options.ApiKey);
                request.Headers.TryAddWithoutValidation("anthropic-version", ApiVersion);
            }, cancellationToken);

            return ReadReplyText(reply.RootElement);
        }

        /// <summary>Joins the <c>text</c> blocks of <c>content</c>, skipping thinking or tool blocks.</summary>
        private static string ReadReplyText(JsonElement root)
        {
            if (!root.TryGetProperty("content", out var blocks) || blocks.ValueKind != JsonValueKind.Array)
                return string.Empty;

            var text = new StringBuilder();
            foreach (var block in blocks.EnumerateArray())
            {
                if (block.TryGetProperty("type", out var type) && type.GetString() == "text"
                    && block.TryGetProperty("text", out var blockText))
                {
                    text.Append(blockText.GetString());
                }
            }
            return text.ToString().Trim();
        }
    }
}
