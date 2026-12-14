using System.Diagnostics;
using NLog;
using VoxSpend.Core.Exceptions;
using VoxSpend.Core.Interfaces.AI;
using VoxSpend.Core.Interfaces.Voices;
using VoxSpend.Core.Services.Ai;
using VoxSpend.Core.Services.TransactionExtraction;

namespace VoxSpend.Core.Services.AudioPipeline
{
    /// <summary>Chooses the pipeline for a voice request and runs it, with fallback and telemetry.</summary>
    public interface IAudioPipelineService
    {
        /// <summary>
        /// Picks the pipeline before anything is paid for, so a bad AI choice fails first (as before).
        /// Dispose the plan after <see cref="RunAsync"/>.
        /// </summary>
        Task<AudioPipelinePlan> PlanAsync(Guid userId, AiSelection? ai);

        Task<AudioExtractionResult> RunAsync(
            AudioPipelinePlan plan, AudioInput audio, Func<Task<ExtractionContext>> loadContext, CancellationToken cancellationToken = default);
    }

    /// <param name="KeyOwner">"user" or "server"; null when not looked up (legacy mode).</param>
    /// <param name="Fallback">Builds the legacy pipeline if <see cref="Primary"/> fails; null when fallback is off or Primary is legacy.</param>
    public sealed record AudioPipelinePlan(
        IAudioTransactionPipeline Primary,
        string? KeyOwner,
        Func<Task<IAudioTransactionPipeline>>? Fallback,
        IDisposable? Owned = null) : IDisposable
    {
        public void Dispose() => Owned?.Dispose();
    }

    /// <summary>
    /// <c>AudioPipeline:Provider</c> = legacy: speech-to-text + the user's AI, exactly as before.
    /// = vertex_ai: whose key is used follows the same rule as the rest of the app (<see cref="IUserAiService"/>):
    /// <list type="bullet">
    /// <item>the user's own Gemini key → the recording goes straight to the Gemini API with their key and model;</item>
    /// <item>the user's own key for another provider (OpenAI, Anthropic, OpenRouter: no audio input) → legacy with their key;</item>
    /// <item>no key of their own → the recording goes straight to Gemini on Vertex AI with the server's Google credentials
    /// (still refused when <c>AiSettings:AllowServerKeyForUsers</c> is off), unless the request picked an
    /// <c>aiProvider</c> / <c>aiModel</c>, which keeps the legacy behaviour for that choice.</item>
    /// </list>
    /// A direct-audio failure (<see cref="AudioPipelineException"/>) re-runs the recording through legacy when
    /// <c>AudioPipeline:FallbackToLegacy</c> is on.
    /// </summary>
    public sealed class AudioPipelineService : IAudioPipelineService
    {
        public const string UserKey = "user";
        public const string ServerKey = "server";

        private static readonly Logger Log = LogManager.GetCurrentClassLogger();

        private readonly IUserAiService _userAi;
        private readonly IVoiceService _voiceService;
        private readonly AudioPipelineOptions _options;
        private readonly IAiServiceProvider? _aiProviders;
        private readonly IGeminiAudioClientFactory? _geminiClients;
        private readonly IAudioTranscoder? _transcoder;
        private readonly IAudioPipelineTelemetry _telemetry;

        public AudioPipelineService(
            IUserAiService userAi,
            IVoiceService voiceService,
            AudioPipelineOptions? options = null,
            IAiServiceProvider? aiProviders = null,
            IGeminiAudioClientFactory? geminiClients = null,
            IAudioTranscoder? transcoder = null,
            IAudioPipelineTelemetry? telemetry = null)
        {
            _userAi = userAi;
            _voiceService = voiceService;
            _options = options ?? AudioPipelineOptions.LegacyOnly;
            _aiProviders = aiProviders;
            _geminiClients = geminiClients;
            _transcoder = transcoder;
            _telemetry = telemetry ?? new LogAudioPipelineTelemetry();

            if (_options.UsesDirectAudio && (_aiProviders == null || _geminiClients == null))
                throw new InvalidOperationException("The vertex_ai audio pipeline needs IAiServiceProvider and IGeminiAudioClientFactory.");
        }

        public async Task<AudioPipelinePlan> PlanAsync(Guid userId, AiSelection? ai)
        {
            if (!_options.UsesDirectAudio)
                return new AudioPipelinePlan(new LegacySttLlmProcessor(_voiceService, await _userAi.GetAsync(userId, ai)), null, null);

            var choice = await _userAi.ResolveAsync(userId, ai);
            var fallback = _options.FallbackToLegacy ? () => LegacyFor(choice, userId, ai) : (Func<Task<IAudioTransactionPipeline>>?)null;

            if (choice.IsUserKey)
            {
                if (choice.Provider == AiProviders.Gemini)
                {
                    var client = _geminiClients!.WithApiKey(choice.UserApiKey!, choice.Model ?? _aiProviders!.DefaultModelFor(AiProviders.Gemini));
                    return new AudioPipelinePlan(new VertexAiAudioProcessor(client, _transcoder), UserKey, fallback, client);
                }

                // Their provider can't take audio: transcribe first, then their own AI, as before
                Log.Debug("Audio pipeline: legacy for the user's own {Provider} key (no direct audio)", choice.Provider);
                return new AudioPipelinePlan(await LegacyFor(choice, userId, ai), UserKey, null);
            }

            if (!string.IsNullOrWhiteSpace(ai?.Provider) || !string.IsNullOrWhiteSpace(ai?.Model))
                return new AudioPipelinePlan(await LegacyFor(choice, userId, ai), ServerKey, null);

            return new AudioPipelinePlan(new VertexAiAudioProcessor(_geminiClients!.Vertex(), _transcoder), ServerKey, fallback);
        }

        public async Task<AudioExtractionResult> RunAsync(
            AudioPipelinePlan plan, AudioInput audio, Func<Task<ExtractionContext>> loadContext, CancellationToken cancellationToken = default)
        {
            var context = Memoize(loadContext);
            try
            {
                return await MeasureAsync(plan.Primary, plan.KeyOwner, audio, context, isFallback: false, cancellationToken);
            }
            catch (AudioPipelineException primaryError) when (plan.Fallback != null)
            {
                // The exception's ToString includes its cause (the provider error)
                Log.Warn(primaryError, "Audio pipeline {Provider} via {Backend} failed ({ErrorType}); falling back to legacy",
                    plan.Primary.Provider, plan.Primary.Backend, LogText.Safe(primaryError.ErrorType));

                IAudioTransactionPipeline legacy;
                try
                {
                    legacy = await plan.Fallback();
                }
                catch (AiProviderUnavailableException ex)
                {
                    // No AI for the legacy step either: report the original failure, not a settings message
                    Log.Warn(ex, "Legacy fallback unavailable");
                    throw primaryError;
                }

                return await MeasureAsync(legacy, plan.KeyOwner, audio, context, isFallback: true, cancellationToken);
            }
        }

        private async Task<IAudioTransactionPipeline> LegacyFor(UserAiChoice choice, Guid userId, AiSelection? ai)
        {
            var aiService = choice.IsUserKey
                ? _aiProviders!.GetWithKey(choice.Provider, choice.UserApiKey!, choice.Model)
                : await _userAi.GetAsync(userId, ai);
            return new LegacySttLlmProcessor(_voiceService, aiService);
        }

        private async Task<AudioExtractionResult> MeasureAsync(
            IAudioTransactionPipeline pipeline, string? keyOwner, AudioInput audio, Func<Task<ExtractionContext>> context,
            bool isFallback, CancellationToken cancellationToken)
        {
            var timer = Stopwatch.StartNew();
            AudioExtractionResult? result = null;
            string? errorType = null;
            try
            {
                result = await pipeline.ExtractAsync(audio, context, cancellationToken);
                return result;
            }
            catch (Exception ex)
            {
                errorType = ErrorTypeOf(ex);
                throw;
            }
            finally
            {
                timer.Stop();
                try
                {
                    _telemetry.Record(new AudioPipelineMetrics(
                        pipeline.Provider, pipeline.Backend, pipeline.Model, keyOwner, timer.ElapsedMilliseconds,
                        audio.SizeBytes, audio.MimeType, result?.Usage?.InputTokens, result?.Usage?.OutputTokens,
                        result != null, errorType, isFallback, result?.Drafts.Count ?? 0));
                }
                catch (Exception telemetryError)
                {
                    Log.Warn(telemetryError, "Could not record audio pipeline telemetry");
                }
            }
        }

        internal static string ErrorTypeOf(Exception ex) => ex switch
        {
            AudioPipelineException pipeline => pipeline.ErrorType,
            AiProviderUnavailableException => "ai_unavailable",
            InvalidOperationException when ex.Message == Interfaces.Voices.SpeechTranscriptionResult.NoSpeechMessage => "no_speech",
            InvalidOperationException => "speech_failed",
            _ => ex.GetType().Name,
        };

        private static Func<Task<ExtractionContext>> Memoize(Func<Task<ExtractionContext>> load)
        {
            Task<ExtractionContext>? loaded = null;
            return () => loaded ??= load();
        }
    }
}
