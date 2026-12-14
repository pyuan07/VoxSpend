using Microsoft.Extensions.Configuration;

namespace VoxSpend.Core.Services.AudioPipeline
{
    /// <summary>
    /// Which pipeline turns a voice recording into draft transactions (<c>AudioPipeline</c> section).
    /// Every value can also come from the flat environment variable named next to it, which is used when the
    /// <c>AudioPipeline:*</c> setting is unset (or still a <c>${...}</c> / <c>PLACEHOLDER</c> value).
    /// </summary>
    public sealed class AudioPipelineOptions
    {
        public const string SectionName = "AudioPipeline";

        /// <summary>Speech-to-text (<c>VoiceSettings:DefaultProvider</c>), then the AI reads the transcript.</summary>
        public const string Legacy = "legacy";

        /// <summary>The recording goes straight to Gemini, which returns the transactions as JSON in one call.</summary>
        public const string VertexAi = "vertex_ai";

        public static readonly IReadOnlyList<string> Providers = new[] { Legacy, VertexAi };

        /// <summary><c>AudioPipeline:Provider</c> / <c>AUDIO_PIPELINE_PROVIDER</c>: <see cref="Legacy"/> (default) or <see cref="VertexAi"/>.</summary>
        public string Provider { get; init; } = Legacy;

        /// <summary>
        /// <c>AudioPipeline:FallbackToLegacy</c> / <c>VERTEX_AI_FALLBACK_TO_LEGACY</c> (default true): when the direct-audio
        /// call fails, run the same recording through the legacy pipeline instead of failing the request.
        /// </summary>
        public bool FallbackToLegacy { get; init; } = true;

        public VertexAiOptions Vertex { get; init; } = new();

        public bool UsesDirectAudio => Provider == VertexAi;

        /// <summary>Legacy only, as before this setting existed.</summary>
        public static AudioPipelineOptions LegacyOnly { get; } = new();

        /// <summary>
        /// Reads the options. An unknown provider is kept as given so <see cref="Validate"/> can report it at startup.
        /// </summary>
        public static AudioPipelineOptions FromConfiguration(IConfiguration configuration)
        {
            string? Read(string key, string envVar) => Usable(configuration[$"{SectionName}:{key}"]) ?? Usable(configuration[envVar]);

            var provider = Read("Provider", "AUDIO_PIPELINE_PROVIDER")?.Trim().ToLowerInvariant().Replace('-', '_') ?? Legacy;
            var fallback = Read("FallbackToLegacy", "VERTEX_AI_FALLBACK_TO_LEGACY");
            var thinkingBudget = Read("Vertex:ThinkingBudget", "VERTEX_AI_THINKING_BUDGET");
            var timeout = Read("Vertex:TimeoutSeconds", "VERTEX_AI_TIMEOUT_SECONDS");

            return new AudioPipelineOptions
            {
                Provider = provider,
                FallbackToLegacy = !bool.TryParse(fallback, out var parsedFallback) || parsedFallback,
                Vertex = new VertexAiOptions
                {
                    ProjectId = Read("Vertex:ProjectId", "VERTEX_AI_PROJECT_ID")?.Trim(),
                    Location = Read("Vertex:Location", "VERTEX_AI_LOCATION")?.Trim() ?? VertexAiOptions.DefaultLocation,
                    Model = Read("Vertex:Model", "VERTEX_AI_MODEL")?.Trim() ?? VertexAiOptions.DefaultModel,
                    ThinkingBudget = int.TryParse(thinkingBudget, out var budget) ? budget : null,
                    TimeoutSeconds = int.TryParse(timeout, out var seconds) ? Math.Clamp(seconds, 5, 180) : VertexAiOptions.DefaultTimeoutSeconds,
                },
            };
        }

        /// <summary>Configuration errors to fail startup with (empty when fine).</summary>
        public IReadOnlyList<string> Validate()
        {
            var errors = new List<string>();
            if (!Providers.Contains(Provider))
                errors.Add($"AudioPipeline:Provider (AUDIO_PIPELINE_PROVIDER) must be one of: {string.Join(", ", Providers)} (got '{Provider}').");
            else if (UsesDirectAudio && string.IsNullOrWhiteSpace(Vertex.ProjectId))
                errors.Add("AudioPipeline:Vertex:ProjectId (VERTEX_AI_PROJECT_ID) is required when the audio pipeline is vertex_ai.");
            return errors;
        }

        private static string? Usable(string? value) =>
            string.IsNullOrWhiteSpace(value)
            || value.StartsWith("PLACEHOLDER", StringComparison.OrdinalIgnoreCase)
            || value.Contains("${", StringComparison.Ordinal)
                ? null
                : value;
    }

    /// <summary>
    /// Gemini on Vertex AI, used for users without their own key. Authenticates with Google Application Default
    /// Credentials: <c>GOOGLE_APPLICATION_CREDENTIALS</c> (service-account JSON path), the attached service account
    /// on Google Cloud, or <c>gcloud auth application-default login</c> locally. No key is stored in settings.
    /// </summary>
    public sealed class VertexAiOptions
    {
        public const string DefaultLocation = "us-central1";
        public const string DefaultModel = "gemini-2.5-flash";
        public const int DefaultTimeoutSeconds = 60;

        /// <summary><c>VERTEX_AI_PROJECT_ID</c></summary>
        public string? ProjectId { get; init; }

        /// <summary><c>VERTEX_AI_LOCATION</c>, e.g. us-central1, asia-southeast1 or global.</summary>
        public string Location { get; init; } = DefaultLocation;

        /// <summary><c>VERTEX_AI_MODEL</c></summary>
        public string Model { get; init; } = DefaultModel;

        /// <summary>
        /// <c>VERTEX_AI_THINKING_BUDGET</c>: thinking tokens for 2.5 models (0 turns thinking off on Flash, which is faster
        /// and cheaper). Unset uses the model's default. Also applied to users' own Gemini keys.
        /// </summary>
        public int? ThinkingBudget { get; init; }

        /// <summary><c>VERTEX_AI_TIMEOUT_SECONDS</c>: per call (5–180).</summary>
        public int TimeoutSeconds { get; init; } = DefaultTimeoutSeconds;
    }
}
