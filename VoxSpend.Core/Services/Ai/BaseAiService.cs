using System.Text;
using System.Text.Json;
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

        public async Task<T?> ProcessAsync<T>(string inputText, string systemPrompt, float temperature = 0.1f, int maxTokens = 300)
        {
            try
            {
                _logger.Debug("AI request to {provider}/{model} - Temperature: {temperature}, MaxTokens: {maxTokens}", Name, Model, temperature, maxTokens);
                _logger.Debug("AI Input - System Prompt: {prompt}", systemPrompt);
                _logger.Debug("AI Input - User Text: {text}", inputText);

                string reply = await GetModelResponseAsync(inputText, systemPrompt, temperature, maxTokens);

                _logger.Debug("AI Output: {reply}", reply);

                return DeserializeResponse<T>(reply);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error calling AI provider {provider}/{model}: {message}", Name, Model, ex.Message);
                return default;
            }
        }

        public async Task<IEnumerable<T>?> ProcessCollectionAsync<T>(string inputText, string systemPrompt, float temperature = 0.1f, int maxTokens = 300)
        {
            return await ProcessAsync<IEnumerable<T>>(inputText, systemPrompt, temperature, maxTokens);
        }

        /// <summary>Sends the prompt to the provider and returns the model's text reply.</summary>
        protected abstract Task<string> GetModelResponseAsync(string inputText, string systemPrompt, float temperature, int maxTokens);

        /// <summary>POSTs <paramref name="body"/> as JSON and returns the parsed reply. Throws with the provider's error text on a non-2xx status.</summary>
        protected async Task<JsonDocument> PostJsonAsync(string url, object body, Action<HttpRequestMessage>? addHeaders = null)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json")
            };
            addHeaders?.Invoke(request);

            using var response = await HttpClient.SendAsync(request);
            var responseText = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                var detail = responseText.Length > MaxErrorBodyLength ? responseText[..MaxErrorBodyLength] + "..." : responseText;
                throw new HttpRequestException(
                    $"{Name} returned {(int)response.StatusCode} {response.ReasonPhrase}: {detail}", null, response.StatusCode);
            }

            return JsonDocument.Parse(responseText);
        }

        protected T? DeserializeResponse<T>(string reply)
        {
            var json = CleanJsonContent(reply);

            // If T is string, return the raw content directly
            if (typeof(T) == typeof(string))
                return (T)(object)json;

            try
            {
                return JsonSerializer.Deserialize<T>(json, ReplyJsonOptions);
            }
            catch (JsonException ex)
            {
                _logger.Error(ex, "AI reply is not valid JSON: {message}. Content: {json}", ex.Message, json);
                return default;
            }
        }

        protected static string CleanJsonContent(string jsonContent)
        {
            if (string.IsNullOrWhiteSpace(jsonContent))
                return string.Empty;

            jsonContent = jsonContent.Trim();

            // Remove markdown code blocks if present
            if (jsonContent.StartsWith("```json"))
                jsonContent = jsonContent.Substring(7);
            else if (jsonContent.StartsWith("```"))
                jsonContent = jsonContent.Substring(3);

            if (jsonContent.EndsWith("```"))
                jsonContent = jsonContent.Substring(0, jsonContent.Length - 3);

            jsonContent = jsonContent.Trim();

            // Reasoning models sometimes add text around the JSON; keep only the outermost object or array
            int start = jsonContent.IndexOfAny(new[] { '{', '[' });
            int end = jsonContent.LastIndexOfAny(new[] { '}', ']' });
            bool hasSurroundingText = start > 0 || end < jsonContent.Length - 1;
            if (start >= 0 && end > start && hasSurroundingText)
                jsonContent = jsonContent.Substring(start, end - start + 1);

            return jsonContent;
        }
    }
}
