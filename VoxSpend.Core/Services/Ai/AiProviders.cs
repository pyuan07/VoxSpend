using Microsoft.Extensions.Configuration;

namespace VoxSpend.Core.Services.Ai
{
    /// <summary>The AI providers VoxSpend can call, with the defaults used when <c>AiSettings:&lt;Provider&gt;</c> leaves a value out.</summary>
    public static class AiProviders
    {
        public const string OpenRouter = "openrouter";
        public const string OpenAi = "openai";
        public const string Anthropic = "anthropic";
        public const string Gemini = "gemini";

        public static readonly IReadOnlyList<string> All = new[] { OpenRouter, OpenAi, Anthropic, Gemini };

        /// <summary>Name of the section under <c>AiSettings</c> that configures the provider.</summary>
        public static string SectionName(string provider) => provider switch
        {
            OpenRouter => "OpenRouter",
            OpenAi => "OpenAI",
            Anthropic => "Anthropic",
            Gemini => "Gemini",
            _ => throw new ArgumentOutOfRangeException(nameof(provider), provider, "Unknown AI provider"),
        };

        public static string DefaultEndpoint(string provider) => provider switch
        {
            OpenRouter => "https://openrouter.ai/api/v1/chat/completions",
            OpenAi => "https://api.openai.com/v1/chat/completions",
            Anthropic => "https://api.anthropic.com/v1/messages",
            Gemini => "https://generativelanguage.googleapis.com/v1beta",
            _ => throw new ArgumentOutOfRangeException(nameof(provider), provider, "Unknown AI provider"),
        };

        public static string DefaultModel(string provider) => provider switch
        {
            OpenRouter => "deepseek/deepseek-r1:free",
            OpenAi => "gpt-4.1-mini",
            Anthropic => "claude-haiku-5-5",
            Gemini => "gemini-2.5-flash",
            _ => throw new ArgumentOutOfRangeException(nameof(provider), provider, "Unknown AI provider"),
        };
    }

    /// <summary>Connection settings for one provider, read from <c>AiSettings:&lt;Provider&gt;</c>.</summary>
    public sealed record AiProviderOptions(
        string Provider,
        string? ApiKey,
        string Endpoint,
        string ModelName,
        string? SiteUrl = null,
        string? SiteName = null)
    {
        /// <summary>
        /// False when the key is missing or is still a placeholder such as <c>PLACEHOLDER_OPENAI_API_KEY</c> or <c>${OPENAI_API_KEY}</c>
        /// (appsettings does not expand <c>${...}</c>; set the real key through <c>AiSettings__OpenAI__ApiKey</c> instead).
        /// </summary>
        public bool HasApiKey =>
            !string.IsNullOrWhiteSpace(ApiKey)
            && !ApiKey.StartsWith("PLACEHOLDER", StringComparison.OrdinalIgnoreCase)
            && !ApiKey.StartsWith("${", StringComparison.Ordinal);

        public static AiProviderOptions FromConfiguration(IConfiguration configuration, string provider)
        {
            var section = configuration.GetSection($"AiSettings:{AiProviders.SectionName(provider)}");
            return new AiProviderOptions(
                provider,
                section["ApiKey"],
                NonEmpty(section["Endpoint"]) ?? AiProviders.DefaultEndpoint(provider),
                NonEmpty(section["ModelName"]) ?? AiProviders.DefaultModel(provider),
                NonEmpty(section["SiteUrl"]),
                NonEmpty(section["SiteName"]));
        }

        private static string? NonEmpty(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
