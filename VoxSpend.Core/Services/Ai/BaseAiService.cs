using System.Buffers;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using NLog;
using VoxSpend.Core.Interfaces.AI;

namespace VoxSpend.Core.Services.Ai
{
    /// <summary>
    /// Shared part of every AI provider: logging, cleaning the reply and parsing it as JSON.
    /// A provider only has to send the system prompt + user text and return the model's raw text reply.
    /// </summary>
    public abstract class BaseAiService : IAiService
    {
        private const int MaxErrorBodyLength = 500;

        private static readonly SearchValues<char> JsonOpeners = SearchValues.Create("{[");

        private static readonly Regex ThinkBlockPattern = new(
            @"<think>.*?</think>",
            RegexOptions.Singleline | RegexOptions.IgnoreCase | RegexOptions.Compiled,
            TimeSpan.FromMilliseconds(200));

        private static readonly JsonSerializerOptions ReplyJsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            // Models sometimes quote numbers ("12.50")
            NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString
        };

        protected readonly ILogger _logger;
        protected readonly HttpClient HttpClient;
        protected readonly AiProviderOptions Options;

        protected BaseAiService(HttpClient httpClient, AiProviderOptions options)
        {
            _logger = LogManager.GetLogger(GetType().FullName);
            HttpClient = httpClient;
            Options = options;
        }

        public string Name => Options.Provider;
        public string Model => Options.ModelName;

        public async Task<T?> ProcessAsync<T>(string inputText, string systemPrompt, float temperature = 0.1f, int maxTokens = 300, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                // Prompt, note and reply hold the user's financial data, so only their sizes are logged
                _logger.Debug("AI request to {Provider}/{Model} - Temperature: {Temperature}, MaxTokens: {MaxTokens}, PromptLength: {PromptLength}, InputLength: {InputLength}",
                    Name, Model, temperature, maxTokens, systemPrompt.Length, inputText.Length);

                string reply = await GetModelResponseAsync(inputText, systemPrompt, temperature, maxTokens, cancellationToken);

                _logger.Debug("AI reply received ({Length} chars)", reply.Length);

                return DeserializeResponse<T>(reply);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (HttpRequestException ex)
            {
                _logger.Error(ex, "AI provider {Provider}/{Model} HTTP failure ({StatusCode})", Name, Model, (int?)ex.StatusCode);
                return default;
            }
            catch (TaskCanceledException ex)
            {
                _logger.Error(ex, "AI provider {Provider}/{Model} request timed out", Name, Model);
                return default;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error calling AI provider {Provider}/{Model}", Name, Model);
                return default;
            }
        }

        /// <summary>Sends the prompt to the provider and returns the model's text reply.</summary>
        protected abstract Task<string> GetModelResponseAsync(string inputText, string systemPrompt, float temperature, int maxTokens, CancellationToken cancellationToken = default);

        /// <summary>POSTs <paramref name="body"/> as JSON and returns the parsed reply. Throws on a non-2xx status without echoing auth error bodies.</summary>
        protected async Task<JsonDocument> PostJsonAsync(string url, object body, Action<HttpRequestMessage>? addHeaders = null, CancellationToken cancellationToken = default)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json")
            };
            addHeaders?.Invoke(request);

            using var response = await HttpClient.SendAsync(request, cancellationToken);
            var responseText = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                // 401/403 bodies from some providers echo the submitted API key; never log or embed them.
                if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
                {
                    throw new HttpRequestException(
                        $"{Name} returned {(int)response.StatusCode} {response.ReasonPhrase}", null, response.StatusCode);
                }

                var detail = responseText.Length > MaxErrorBodyLength ? responseText[..MaxErrorBodyLength] + "..." : responseText;
                throw new HttpRequestException(
                    $"{Name} returned {(int)response.StatusCode} {response.ReasonPhrase}: {detail}", null, response.StatusCode);
            }

            return JsonDocument.Parse(responseText);
        }

        protected T? DeserializeResponse<T>(string reply)
        {
            if (typeof(T) == typeof(string))
                return (T)(object)(reply?.Trim() ?? string.Empty);

            var sanitized = StripThinkingAndFences(reply);
            var primary = CleanJsonContent(reply);

            try
            {
                return JsonSerializer.Deserialize<T>(primary, ReplyJsonOptions);
            }
            catch (JsonException primaryEx)
            {
                if (TryDeserializeBalancedCandidate<T>(sanitized, out var recovered))
                    return recovered;

                _logger.Error(primaryEx, "{Provider}/{Model} reply is not valid JSON ({Length} chars)", Name, Model, primary.Length);
                return default;
            }
        }

        private static bool TryDeserializeBalancedCandidate<T>(string content, out T? result)
        {
            for (var start = 0; start < content.Length; start++)
            {
                var open = content[start];
                if (open is not ('{' or '['))
                    continue;

                if (!TryExtractBalancedJson(content, start, out var endIndex))
                    continue;

                var candidate = content[start..(endIndex + 1)];
                try
                {
                    var deserialized = JsonSerializer.Deserialize<T>(candidate, ReplyJsonOptions);
                    if (deserialized is not null)
                    {
                        result = deserialized;
                        return true;
                    }
                }
                catch (JsonException)
                {
                    // Skip non-matching balanced JSON fragments (e.g. prose footnotes like [1])
                }
            }

            result = default;
            return false;
        }

        private static string StripThinkingAndFences(string jsonContent)
        {
            if (string.IsNullOrWhiteSpace(jsonContent))
                return string.Empty;

            jsonContent = ThinkBlockPattern.Replace(jsonContent, string.Empty).Trim();

            // Models often wrap JSON in a markdown fence (```json or ```JSON)
            if (jsonContent.StartsWith("```json", StringComparison.OrdinalIgnoreCase))
            {
                jsonContent = jsonContent.Substring(7);
            }
            else if (jsonContent.StartsWith("```", StringComparison.Ordinal))
            {
                var firstNewline = jsonContent.IndexOf('\n');
                var firstBrace = jsonContent.AsSpan().IndexOfAny(JsonOpeners);
                jsonContent = firstNewline >= 0 && (firstBrace < 0 || firstNewline < firstBrace)
                    ? jsonContent[(firstNewline + 1)..]
                    : jsonContent[3..];
            }

            if (jsonContent.EndsWith("```", StringComparison.Ordinal))
                jsonContent = jsonContent[..^3];

            return jsonContent.Trim();
        }

        protected static string CleanJsonContent(string jsonContent)
        {
            jsonContent = StripThinkingAndFences(jsonContent);
            if (jsonContent.Length == 0)
                return string.Empty;

            if (IsValidJson(jsonContent))
                return jsonContent;

            // Scan for the first balanced JSON object or array that parses cleanly, skipping prose brackets.
            for (var start = 0; start < jsonContent.Length; start++)
            {
                var open = jsonContent[start];
                if (open is not ('{' or '['))
                    continue;

                if (TryExtractBalancedJson(jsonContent, start, out var endIndex))
                {
                    var candidate = jsonContent[start..(endIndex + 1)];
                    if (IsValidJson(candidate))
                        return candidate;
                }
            }

            return jsonContent;
        }

        private static bool TryExtractBalancedJson(string text, int start, out int endIndex)
        {
            var open = text[start];
            var close = open == '{' ? '}' : ']';
            var depth = 0;
            var strings = new JsonStringTracker();

            for (var i = start; i < text.Length; i++)
            {
                var c = text[i];
                if (strings.IsInsideString(c))
                    continue;

                if (c == open)
                {
                    depth++;
                }
                else if (c == close && --depth == 0)
                {
                    endIndex = i;
                    return true;
                }
            }

            endIndex = -1;
            return false;
        }

        /// <summary>
        /// Fed one character at a time; says whether it belongs to a JSON string literal (quotes and escapes
        /// included), so brackets inside strings are not counted.
        /// </summary>
        private sealed class JsonStringTracker
        {
            private bool _inString;
            private bool _escaped;

            public bool IsInsideString(char c)
            {
                if (!_inString)
                {
                    _inString = c == '"';
                    return _inString;
                }

                if (_escaped)
                    _escaped = false;
                else if (c == '\\')
                    _escaped = true;
                else if (c == '"')
                    _inString = false;
                return true;
            }
        }

        private static bool IsValidJson(string candidate)
        {
            try
            {
                using var _ = JsonDocument.Parse(candidate);
                return true;
            }
            catch (JsonException)
            {
                return false;
            }
        }
    }
}
