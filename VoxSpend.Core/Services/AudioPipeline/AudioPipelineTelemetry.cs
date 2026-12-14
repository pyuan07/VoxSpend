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
    /// Writes one structured log event per attempt (logger <c>VoxSpend.AudioPipeline</c>). The message reads
    /// <c>provider … latency_ms=… audio_size_bytes=… mime_type=… input_tokens=… output_tokens=… success=… error_type=…</c>;
    /// the structured properties are the PascalCase names (Provider, LatencyMs, AudioSizeBytes, MimeType, InputTokens,
    /// OutputTokens, Success, ErrorType, KeyOwner, Fallback, Drafts). Info level, so it is not sent to Sentry.
    /// Text values are passed through <see cref="LogText.Safe"/>: the MIME type and a user's model name come from the client.
    /// </summary>
    public sealed class LogAudioPipelineTelemetry : IAudioPipelineTelemetry
    {
        private static readonly Logger Log = LogManager.GetLogger("VoxSpend.AudioPipeline");

        public void Record(AudioPipelineMetrics metrics) =>
            Log.Info("Audio pipeline {Provider} via {Backend}/{Model} (key {KeyOwner}): success={Success} error_type={ErrorType} " +
                     "latency_ms={LatencyMs} audio_size_bytes={AudioSizeBytes} mime_type={MimeType} " +
                     "input_tokens={InputTokens} output_tokens={OutputTokens} fallback={Fallback} drafts={Drafts}",
                LogText.Safe(metrics.Provider), LogText.Safe(metrics.Backend), LogText.Safe(metrics.Model),
                LogText.Safe(metrics.KeyOwner ?? "unknown"), metrics.Success, LogText.Safe(metrics.ErrorType),
                metrics.LatencyMs, metrics.AudioSizeBytes, LogText.Safe(metrics.MimeType),
                metrics.InputTokens, metrics.OutputTokens, metrics.IsFallback, metrics.DraftCount);
    }
}
