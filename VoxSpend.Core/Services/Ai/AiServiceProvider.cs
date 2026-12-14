using System.Text.RegularExpressions;
using Microsoft.Extensions.Configuration;
using NLog;
using VoxSpend.Core.Exceptions;
using VoxSpend.Core.Interfaces.AI;

namespace VoxSpend.Core.Services.Ai
{
    /// <summary>
    /// Picks the AI provider for a request. Reads every <c>AiSettings:&lt;Provider&gt;</c> section once;
    /// a provider without an API key is never handed out (the caller gets a clear error instead).
    /// </summary>
    public class AiServiceProvider : IAiServiceProvider
    {
        public const string HttpClientName = "AiProviders";
        public const string ByokHttpClientName = "AiProviders:byok";

        public static string HttpClientNameFor(string provider) =>
            $"{HttpClientName}:{provider.Trim().ToLowerInvariant()}";

        // Model ids look like "gpt-4.1-mini", "deepseek/deepseek-r1:free", "models/gemini-2.5-flash"
        private static readonly Regex ModelNamePattern = new(
            @"^[A-Za-z0-9][A-Za-z0-9._:/@-]{0,127}$", RegexOptions.Compiled, TimeSpan.FromMilliseconds(100));
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();

        private readonly IHttpClientFactory _httpClientFactory;
        private readonly Dictionary<string, AiProviderOptions> _configured;
        private readonly Dictionary<string, AiProviderOptions> _all;
        private readonly bool _allowModelOverride;

        public string DefaultProvider { get; }

        public AiServiceProvider(IHttpClientFactory httpClientFactory, IConfiguration configuration)
        {
            _httpClientFactory = httpClientFactory;
            _allowModelOverride = configuration.GetValue("AiSettings:AllowRequestModelOverride", false);
            DefaultProvider = Normalize(configuration["AiSettings:DefaultProvider"]) ?? AiProviders.OpenRouter;

            _all = AiProviders.All
                .Select(name => AiProviderOptions.FromConfiguration(configuration, name))
                .ToDictionary(options => options.Provider, StringComparer.OrdinalIgnoreCase);
            _configured = _all.Values
                .Where(options => options.HasApiKey)
                .ToDictionary(options => options.Provider, StringComparer.OrdinalIgnoreCase);

            if (!_configured.ContainsKey(DefaultProvider))
                Log.Warn("Default AI provider '{Provider}' has no API key configured; AI extraction will fail until its AiSettings ApiKey is set",
                    DefaultProvider);
        }

        public IReadOnlyList<AiProviderInfo> GetAvailableProviders() =>
            AiProviders.All
                .Where(_configured.ContainsKey)
                .Select(name => new AiProviderInfo(name, _configured[name].ModelName))
                .ToList();

        public IAiService Get(string? provider = null, string? model = null)
        {
            var name = Normalize(provider) ?? DefaultProvider;

            if (!AiProviders.All.Contains(name))
                throw new AiProviderUnavailableException(
                    $"Unknown AI provider '{name}'. Supported: {string.Join(", ", AiProviders.All)}.");

            if (!_configured.TryGetValue(name, out var options))
                throw new AiProviderUnavailableException(
                    $"AI provider '{name}' is not configured. Set AiSettings:{AiProviders.SectionName(name)}:ApiKey.");

            var requestedModel = string.IsNullOrWhiteSpace(model) ? null : model.Trim();
            if (requestedModel != null && requestedModel != options.ModelName)
            {
                if (!_allowModelOverride)
                    throw new AiProviderUnavailableException(
                        "Choosing the AI model per request is turned off (AiSettings:AllowRequestModelOverride).");
                if (!IsValidModelName(requestedModel))
                    throw new AiProviderUnavailableException($"'{requestedModel}' is not a valid model name.");

                options = options with { ModelName = requestedModel };
            }

            return Create(options, _httpClientFactory.CreateClient(HttpClientNameFor(name)));
        }

        public IAiService GetWithKey(string provider, string apiKey, string? model = null)
        {
            var name = Normalize(provider);
            if (name == null || !_all.TryGetValue(name, out var template))
                throw new AiProviderUnavailableException(
                    $"Unknown AI provider '{provider}'. Supported: {string.Join(", ", AiProviders.All)}.");

            var modelName = string.IsNullOrWhiteSpace(model) ? template.ModelName : model.Trim();
            if (!IsValidModelName(modelName))
                throw new AiProviderUnavailableException($"'{modelName}' is not a valid model name.");

            // Only the key and model come from the user; the endpoint stays the configured one
            return Create(template with { ApiKey = apiKey, ModelName = modelName },
                _httpClientFactory.CreateClient(ByokHttpClientName));
        }

        public string DefaultModelFor(string provider) =>
            _all.TryGetValue(provider, out var options) ? options.ModelName : AiProviders.DefaultModel(provider);

        /// <summary>Builds the service for <paramref name="options"/>. Used directly by the evaluation suite.</summary>
        public static IAiService Create(AiProviderOptions options, HttpClient httpClient) => options.Provider switch
        {
            AiProviders.OpenRouter => new OpenRouterService(httpClient, options),
            AiProviders.OpenAi => new OpenAiService(httpClient, options),
            AiProviders.Anthropic => new AnthropicService(httpClient, options),
            AiProviders.Gemini => new GeminiService(httpClient, options),
            _ => throw new AiProviderUnavailableException($"Unknown AI provider '{options.Provider}'."),
        };

        public static bool IsValidModelName(string model)
        {
            if (string.IsNullOrWhiteSpace(model)
                || model.Contains("..", StringComparison.Ordinal)
                || model.EndsWith('/'))
            {
                return false;
            }

            try
            {
                return ModelNamePattern.IsMatch(model);
            }
            catch (RegexMatchTimeoutException)
            {
                return false;
            }
        }

        private static string? Normalize(string? provider) =>
            string.IsNullOrWhiteSpace(provider) ? null : provider.Trim().ToLowerInvariant();
    }
}
