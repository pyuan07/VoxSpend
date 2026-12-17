using System.Text;
using System.Text.Json;

namespace VoxSpend.Core.Services.Ai
{
    /// <summary>Google's official Gemini API (<c>AiSettings:Gemini</c>), <c>models/{model}:generateContent</c>.</summary>
    public sealed class GeminiService : BaseAiService
    {
        public GeminiService(HttpClient httpClient, AiProviderOptions options) : base(httpClient, options)
        {
        }

        protected override async Task<string> GetModelResponseAsync(string inputText, string systemPrompt, float temperature, int maxTokens, CancellationToken cancellationToken = default)
        {
            var body = new
            {
                systemInstruction = new { parts = new[] { new { text = systemPrompt } } },
                contents = new[] { new { role = "user", parts = new[] { new { text = inputText } } } },
                generationConfig = new { temperature, maxOutputTokens = maxTokens },
            };

            using var reply = await PostJsonAsync(BuildUrl(), body, request =>
                request.Headers.TryAddWithoutValidation("x-goog-api-key", Options.ApiKey), cancellationToken);

            return ReadReplyText(reply.RootElement);
        }

        private string BuildUrl()
        {
            // Accept both "gemini-2.5-flash" and "models/gemini-2.5-flash"
            var model = Options.ModelName.StartsWith("models/", StringComparison.Ordinal)
                ? Options.ModelName["models/".Length..]
                : Options.ModelName;
            return $"{Options.Endpoint.TrimEnd('/')}/models/{Uri.EscapeDataString(model)}:generateContent";
        }

        /// <summary>Joins the text parts of the first candidate, skipping the model's "thought" parts.</summary>
        private static string ReadReplyText(JsonElement root)
        {
            if (!root.TryGetProperty("candidates", out var candidates) || candidates.ValueKind != JsonValueKind.Array
                || candidates.GetArrayLength() == 0)
                return string.Empty;

            if (!candidates[0].TryGetProperty("content", out var content) || !content.TryGetProperty("parts", out var parts)
                || parts.ValueKind != JsonValueKind.Array)
                return string.Empty;

            var text = new StringBuilder();
            foreach (var part in parts.EnumerateArray())
            {
                var isThought = part.TryGetProperty("thought", out var thought) && thought.ValueKind == JsonValueKind.True;
                if (!isThought && part.TryGetProperty("text", out var partText))
                    text.Append(partText.GetString());
            }
            return text.ToString().Trim();
        }
    }
}
