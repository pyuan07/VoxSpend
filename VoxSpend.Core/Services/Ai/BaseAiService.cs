using System.Net;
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
            => AiReplyJsonExtractor.Deserialize<T>(reply, _logger, Name, Model);

        protected static string CleanJsonContent(string jsonContent)
            => AiReplyJsonExtractor.CleanJsonContent(jsonContent);
    }
}
