using NLog;

namespace VoxSpend.Core.Services.AudioPipeline
{
    /// <summary>
    /// One attempt of one pipeline, for comparing them. Holds no audio, transcript or amounts: recordings are personal
    /// financial data. <see cref="KeyOwner"/> is "user", "server" or null when not known (legacy mode).
    /// </summary>
    public sealed record AudioPipelineMetrics(
        string Provider,
        string Backend,
        string Model,
        string? KeyOwner,
        long LatencyMs,
        int AudioSizeBytes,
        string MimeType,
        int? InputTokens,
        int? OutputTokens,
        bool Success,
        string? ErrorType,
        bool IsFallback,
        int DraftCount);

    public interface IAudioPipelineTelemetry
    {
        void Record(AudioPipelineMetrics metrics);
    }

    /// <summary>
    /// Writes one structured log event per attempt (logger <c>VoxSpend.AudioPipeline</c>), with snake_case properties:
    /// provider, backend, model, key_owner, latency_ms, audio_size_bytes, mime_type, input_tokens, output_tokens, success,
    /// error_type, fallback, drafts. Info level, so it is not sent to Sentry.
    /// </summary>
    public sealed class LogAudioPipelineTelemetry : IAudioPipelineTelemetry
    {
        private static readonly Logger Log = LogManager.GetLogger("VoxSpend.AudioPipeline");

        public void Record(AudioPipelineMetrics m) =>
            Log.Info("Audio pipeline {provider} via {backend}/{model} (key {key_owner}): success={success} error_type={error_type} " +
                     "latency_ms={latency_ms} audio_size_bytes={audio_size_bytes} mime_type={mime_type} " +
                     "input_tokens={input_tokens} output_tokens={output_tokens} fallback={fallback} drafts={drafts}",
                m.Provider, m.Backend, m.Model, m.KeyOwner ?? "unknown", m.Success, m.ErrorType,
                m.LatencyMs, m.AudioSizeBytes, m.MimeType,
                m.InputTokens, m.OutputTokens, m.IsFallback, m.DraftCount);
    }
}
