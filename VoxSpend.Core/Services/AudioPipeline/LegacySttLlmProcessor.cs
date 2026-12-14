using NLog;
using VoxSpend.Core.Interfaces.AI;
using VoxSpend.Core.Interfaces.Voices;
using VoxSpend.Core.Services.TransactionExtraction;

namespace VoxSpend.Core.Services.AudioPipeline
{
    /// <summary>
    /// The original two-step pipeline, unchanged: speech-to-text (<see cref="IVoiceService"/>), then the user's AI
    /// reads the transcript (<see cref="TransactionExtractor"/>).
    /// </summary>
    public sealed class LegacySttLlmProcessor : IAudioTransactionPipeline
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();

        private readonly IVoiceService _voiceService;
        private readonly TransactionExtractor _extractor;
        private readonly string _voiceName;

        public LegacySttLlmProcessor(IVoiceService voiceService, IAiService ai)
        {
            _voiceService = voiceService;
            _extractor = new TransactionExtractor(ai);
            _voiceName = VoiceName(voiceService);
            Backend = $"{_voiceName}+{ai.Name}";
            Model = ai.Model;
        }

        public string Provider => AudioPipelineOptions.Legacy;
        public string Backend { get; }
        public string Model { get; }

        public async Task<AudioExtractionResult> ExtractAsync(
            AudioInput audio, Func<Task<ExtractionContext>> loadContext, CancellationToken cancellationToken = default)
        {
            await using var stream = audio.OpenStream();
            var result = await _voiceService.ConvertSpeechToTextAsync(stream, audio.Language);
            Log.Debug("Transcript status: {Status} ({Length} chars)", result.Status, result.Transcript?.Length ?? 0);

            if (result.Status == SpeechTranscriptionStatus.Error)
                throw new InvalidOperationException(result.ErrorMessage ?? "Speech recognition failed");

            if (result.Status == SpeechTranscriptionStatus.NoSpeech || string.IsNullOrWhiteSpace(result.Transcript))
                throw new InvalidOperationException(SpeechTranscriptionResult.NoSpeechMessage);

            var drafts = await _extractor.ExtractAsync(result.Transcript, await loadContext());
            return new AudioExtractionResult(drafts, result.Transcript);
        }

        /// <summary>"AzureSpeechVoiceService" → "azurespeech", for telemetry.</summary>
        private static string VoiceName(IVoiceService voiceService)
        {
            var name = voiceService.GetType().Name;
            if (name.EndsWith("VoiceService", StringComparison.Ordinal))
                name = name[..^"VoiceService".Length];
            return name.ToLowerInvariant();
        }
    }
}
