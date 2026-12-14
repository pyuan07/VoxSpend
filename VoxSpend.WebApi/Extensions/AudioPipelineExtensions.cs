using VoxSpend.Core.Services.AudioPipeline;

namespace VoxSpend.WebApi.Extensions;

public static class AudioPipelineExtensions
{
    /// <summary>
    /// The voice-to-transaction pipeline: <c>AudioPipeline:Provider</c> (env <c>AUDIO_PIPELINE_PROVIDER</c>) is
    /// <c>legacy</c> (speech-to-text + AI, the default) or <c>vertex_ai</c> (audio straight to Gemini). Switching needs
    /// no code change; <see cref="ConfigurationExtensions.ValidateVoxSpendConfiguration"/> checks the values at startup.
    /// </summary>
    public static IServiceCollection AddVoxSpendAudioPipeline(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton(AudioPipelineOptions.FromConfiguration(configuration));
        services.AddSingleton<IAudioPipelineTelemetry, LogAudioPipelineTelemetry>();
        services.AddSingleton<IAudioTranscoder, FfmpegAudioTranscoder>();
        // Holds the shared Vertex AI client (created on first use, with Application Default Credentials)
        services.AddSingleton<IGeminiAudioClientFactory, GoogleGenAiAudioClientFactory>();
        services.AddScoped<IAudioPipelineService, AudioPipelineService>();
        return services;
    }
}
