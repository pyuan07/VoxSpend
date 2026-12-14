using VoxSpend.Core.DTOs;
using VoxSpend.Core.Services.TransactionExtraction;

namespace VoxSpend.Core.Services.AudioPipeline
{
    /// <summary>
    /// One way of turning a recording into draft transactions. Both implementations return the same
    /// <see cref="CreateTransactionDto"/> drafts (through <see cref="ExtractedTransactionMapper"/>), so callers can't tell them apart.
    /// </summary>
    public interface IAudioTransactionPipeline
    {
        /// <summary>For telemetry: <see cref="AudioPipelineOptions.Legacy"/> or <see cref="AudioPipelineOptions.VertexAi"/>.</summary>
        string Provider { get; }

        /// <summary>Where the call went, e.g. "azure+openrouter", "vertex", "gemini_api".</summary>
        string Backend { get; }

        string Model { get; }

        /// <param name="loadContext">
        /// Loads the user's accounts and categories. The legacy pipeline calls it after transcription (as before);
        /// it is memoised, so a fallback after a direct-audio attempt does not load twice.
        /// </param>
        /// <exception cref="AudioPipelineException">The pipeline itself failed (no answer, invalid reply, provider error).</exception>
        Task<AudioExtractionResult> ExtractAsync(AudioInput audio, Func<Task<ExtractionContext>> loadContext, CancellationToken cancellationToken = default);
    }

    /// <param name="Transcript">What was said, saved on each draft as <c>OriginalVoiceText</c>.</param>
    public sealed record AudioExtractionResult(IReadOnlyList<CreateTransactionDto> Drafts, string Transcript, TokenUsage? Usage = null);

    /// <summary>Token counts when the provider reports them. Output includes thinking tokens (both are billed as output).</summary>
    public sealed record TokenUsage(int? InputTokens, int? OutputTokens);

    /// <summary>
    /// A pipeline failure that a fallback may recover from. <see cref="ErrorType"/> is a short code for telemetry;
    /// the message is safe to show the user.
    /// </summary>
    public class AudioPipelineException : InvalidOperationException
    {
        public string ErrorType { get; }

        public AudioPipelineException(string errorType, string message, Exception? innerException = null)
            : base(message, innerException)
        {
            ErrorType = errorType;
        }
    }
}
