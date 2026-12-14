using System.Text.Json;
using System.Text.Json.Serialization;
using NLog;
using VoxSpend.Core.Interfaces.Voices;
using VoxSpend.Core.Services.TransactionExtraction;
using VoxSpend.Core.Services.Voices;

namespace VoxSpend.Core.Services.AudioPipeline
{
    /// <summary>
    /// Audio → Gemini → JSON in one call: no speech-to-text step. The recording is sent inline with the extraction
    /// prompt (<see cref="TransactionExtractionPrompt.Build"/> with <c>fromAudio</c>) and a response schema, and the
    /// reply goes through the same <see cref="ExtractedTransactionMapper"/> as the legacy pipeline.
    /// Runs on Vertex AI with the server's credentials, or on the Gemini API with a user's own key.
    /// </summary>
    public sealed class VertexAiAudioProcessor : IAudioTransactionPipeline
    {
        public const string FailedMessage = "Couldn't process the recording. Please try again.";

        private static readonly Logger Log = LogManager.GetCurrentClassLogger();

        private static readonly JsonSerializerOptions ReplyJsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            NumberHandling = JsonNumberHandling.AllowReadingFromString,
        };

        private readonly IGeminiAudioClient _client;
        private readonly IAudioTranscoder? _transcoder;

        public VertexAiAudioProcessor(IGeminiAudioClient client, IAudioTranscoder? transcoder = null)
        {
            _client = client;
            _transcoder = transcoder;
        }

        public string Provider => AudioPipelineOptions.VertexAi;
        public string Backend => _client.Backend;
        public string Model => _client.Model;

        public async Task<AudioExtractionResult> ExtractAsync(
            AudioInput audio, Func<Task<ExtractionContext>> loadContext, CancellationToken cancellationToken = default)
        {
            var context = await loadContext();
            var prompt = BuildPrompt(context, audio.Language);
            var toSend = await PrepareAudioAsync(audio, cancellationToken);

            GeminiAudioReply reply;
            try
            {
                reply = await _client.GenerateAsync(toSend.Data, toSend.MimeType, prompt, cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
            {
                throw new AudioPipelineException(ErrorType(ex), FailedMessage, ex);
            }

            var parsed = Parse(reply.Json);
            if (parsed == null)
            {
                Log.Warn("{Backend} reply is not valid JSON ({Length} chars, finish reason {FinishReason})",
                    LogText.Safe(Backend), reply.Json?.Length ?? 0, LogText.Safe(reply.FinishReason));
                throw new AudioPipelineException("invalid_json", FailedMessage);
            }

            var transcript = parsed.Transcript?.Trim() ?? string.Empty;
            if (transcript.Length == 0 && parsed.Transactions.Count == 0)
                throw new InvalidOperationException(SpeechTranscriptionResult.NoSpeechMessage);

            var drafts = parsed.Transactions
                .Select(extracted => ExtractedTransactionMapper.ToCreateDto(extracted, context))
                .OfType<DTOs.CreateTransactionDto>()
                .ToList();
            return new AudioExtractionResult(drafts, transcript, reply.Usage);
        }

        internal static string BuildPrompt(ExtractionContext context, string? language)
        {
            var prompt = TransactionExtractionPrompt.Build(context, fromAudio: true);
            var appLanguage = SpeechLanguages.Normalize(language);
            if (appLanguage == null)
                return prompt;
            // A hint only: users mix languages, so the model must not force everything into this one
            return prompt + $"{Environment.NewLine}The user's usual speech language is {SpeechLanguages.ToLocale(appLanguage)}; it may be mixed with other languages.{Environment.NewLine}";
        }

        private async Task<AudioInput> PrepareAudioAsync(AudioInput audio, CancellationToken cancellationToken)
        {
            if (AudioMimeTypes.IsGeminiNative(audio.MimeType) || _transcoder == null)
                return audio;
            // WebM / MP4 aren't on Gemini's documented list: convert when we can, else send as recorded
            return await _transcoder.ToFlacAsync(audio, cancellationToken) ?? audio;
        }

        internal static DirectAudioResponse? Parse(string? json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return null;
            try
            {
                return JsonSerializer.Deserialize<DirectAudioResponse>(json, ReplyJsonOptions);
            }
            catch (JsonException)
            {
                return null;
            }
        }

        /// <summary>A short code for telemetry, e.g. "http_429", "timeout", "auth".</summary>
        internal static string ErrorType(Exception ex) => ex switch
        {
            Google.GenAI.ApiException api => $"http_{api.StatusCode}",
            HttpRequestException { StatusCode: { } status } => $"http_{(int)status}",
            TaskCanceledException or TimeoutException or OperationCanceledException => "timeout",
            // No Application Default Credentials (ArgumentException from the SDK) or no project configured
            ArgumentException or InvalidOperationException when ex.Message.Contains("credential", StringComparison.OrdinalIgnoreCase)
                || ex.Message.Contains("ProjectId", StringComparison.Ordinal) => "auth",
            _ => ex.GetType().Name,
        };
    }

    /// <summary>The JSON shape the direct-audio call returns (see <see cref="GoogleGenAiAudioClient.ResponseSchema"/>).</summary>
    public sealed class DirectAudioResponse
    {
        public string? Transcript { get; set; }
        public List<ExtractedTransaction> Transactions { get; set; } = new();
    }
}
