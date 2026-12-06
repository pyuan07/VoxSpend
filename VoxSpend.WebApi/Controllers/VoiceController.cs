using Microsoft.AspNetCore.Mvc;
using VoxSpend.WebApi.Models.Common;
using VoxSpend.Core.DTOs;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Services.Voices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Claims;
using VoxSpend.Core.Interfaces.Voices;
using VoxSpend.Core.Interfaces.AI;

namespace VoxSpend.WebApi.Controllers
{
    [EnableRateLimiting("ApiPolicy")]
    public class VoiceController : BaseController
    {
        /// <summary>
        /// 10 MB: roughly 5 minutes of 16 kHz WAV or well over 30 minutes of Opus/WebM.
        /// Bounds speech-to-text cost and memory per request.
        /// </summary>
        public const long MaxAudioUploadBytes = 10 * 1024 * 1024;

        /// <summary>
        /// Every character of a typed note is sent to the AI model, so cap it to bound cost per request.
        /// </summary>
        public const int MaxNoteLength = 2000;

        private static readonly string[] AllowedNonAudioContentTypes = { "video/webm", "video/mp4" };

        private readonly IVoiceServiceProvider _voiceServiceProvider;
        private readonly ITransactionProcessingService _transactionProcessing;
        private readonly IAiServiceProvider _aiServiceProvider;

        public VoiceController(
            IVoiceServiceProvider voiceServiceProvider,
            ITransactionProcessingService transactionProcessing,
            IAiServiceProvider aiServiceProvider)
        {
            _aiServiceProvider = aiServiceProvider ?? throw new ArgumentNullException(nameof(aiServiceProvider));
            _transactionProcessing = transactionProcessing ?? throw new ArgumentNullException(nameof(transactionProcessing));
            _voiceServiceProvider = voiceServiceProvider ?? throw new ArgumentNullException(nameof(voiceServiceProvider));
        }

        /// <summary>
        /// Converts voice audio to text using the specified provider
        /// </summary>
        /// <param name="audioFile">The audio file to transcribe</param>
        /// <param name="language">Optional language code (e.g., "en", "fr", "cn")</param>
        /// <param name="provider">Voice recognition provider to use (vosk or deepgram)</param>
        /// <returns>Transcribed text</returns>
        [HttpPost("transcribe")]
        [RequestSizeLimit(MaxAudioUploadBytes)]
        [RequestFormLimits(MultipartBodyLengthLimit = MaxAudioUploadBytes)]
        public async Task<IActionResult> Transcribe(IFormFile audioFile, [FromQuery] string? language = null, [FromQuery] string? provider = null)
        {
            var validationError = ValidateAudioFile(audioFile);
            if (validationError != null)
            {
                return ErrorResponse(validationError);
            }

            try
            {
                // Normalize: pass null for "auto" so each service applies its own auto-detect logic
                string normalizedLanguage = string.IsNullOrEmpty(language) || string.Equals(language, "auto", StringComparison.OrdinalIgnoreCase)
                    ? null
                    : language;

                var voiceService = _voiceServiceProvider.GetService(provider);
                using var stream = audioFile.OpenReadStream();
                var transcription = await voiceService.ConvertSpeechToTextAsync(stream, normalizedLanguage);

                if (!transcription.IsSuccess)
                {
                    return ErrorResponse(transcription.ErrorMessage ?? "No speech detected in the audio.");
                }

                return SuccessResponse(transcription.Transcript);
            }
            catch (Exception ex)
            {
                return HandleException(ex, "Error transcribing audio");
            }
        }

        /// <param name="timeZone">The user's IANA time zone (e.g. "Asia/Kuala_Lumpur"), so "yesterday" means the user's yesterday.</param>
        /// <param name="aiProvider">Optional AI provider (openrouter, openai, anthropic, gemini); defaults to AiSettings:DefaultProvider.</param>
        /// <param name="aiModel">Optional model name; only accepted when AiSettings:AllowRequestModelOverride is true.</param>
        [HttpPost("voice-to-transaction")]
        [RequestSizeLimit(MaxAudioUploadBytes)]
        [RequestFormLimits(MultipartBodyLengthLimit = MaxAudioUploadBytes)]
        public async Task<IActionResult> ExtractTransactionDetails(
            IFormFile audioFile,
            [FromQuery] string? language = null,
            [FromQuery] string? timeZone = null,
            [FromQuery] string? aiProvider = null,
            [FromQuery] string? aiModel = null,
            [FromQuery] int? accountId = null)
        {
            var validationError = ValidateAudioFile(audioFile);
            if (validationError != null)
            {
                return ErrorResponse(validationError);
            }

            try
            {
                string normalizedLanguage = string.IsNullOrEmpty(language) || string.Equals(language, "auto", StringComparison.OrdinalIgnoreCase)
                    ? null
                    : language;

                var userId = GetCurrentUserId();
                using var stream = audioFile.OpenReadStream();
                var transactions = await _transactionProcessing.ExtractFromSpeechAsync(
                    stream, userId, normalizedLanguage, timeZone, new AiSelection(aiProvider, aiModel), accountId);
                if (transactions.Count == 0)
                {
                    return ErrorResponse("Failed to extract transaction details. Could not understand the speech.");
                }

                return SuccessResponse(transactions);
            }
            catch (Exception ex)
            {
                return HandleException(ex, "Error extracting transaction details");
            }
        }

        /// <param name="AiProvider">Optional AI provider; defaults to AiSettings:DefaultProvider.</param>
        /// <param name="AiModel">Optional model name; only accepted when AiSettings:AllowRequestModelOverride is true.</param>
        /// <param name="AccountId">The account picked in the add sheet; used for items that name no account.</param>
        public record TextToTransactionRequest(string Text, string? TimeZone, string? AiProvider = null, string? AiModel = null, int? AccountId = null);

        /// <summary>Same as voice-to-transaction, for a typed note.</summary>
        [HttpPost("text-to-transaction")]
        public async Task<IActionResult> ExtractTransactionsFromText([FromBody] TextToTransactionRequest request)
        {
            if (string.IsNullOrWhiteSpace(request?.Text))
            {
                return ErrorResponse("Text is empty");
            }

            if (request.Text.Length > MaxNoteLength)
            {
                return ErrorResponse($"Text is too long (max {MaxNoteLength} characters).");
            }

            try
            {
                var transactions = await _transactionProcessing.ExtractFromTextAsync(
                    request.Text, GetCurrentUserId(), request.TimeZone, new AiSelection(request.AiProvider, request.AiModel), request.AccountId);
                if (transactions.Count == 0)
                {
                    return ErrorResponse("No transaction found in the text.");
                }

                return SuccessResponse(transactions);
            }
            catch (Exception ex)
            {
                return HandleException(ex, "Error extracting transaction details");
            }
        }

        /// <summary>
        /// Gets information about available voice services
        /// </summary>
        /// <returns>List of available voice services and the default provider</returns>
        [HttpGet("services")]
        public IActionResult GetVoiceServices()
        {
            var defaultProvider = _voiceServiceProvider.CurrentServiceName;
            
            var result = new
            {
                DefaultProvider = defaultProvider,
                AvailableServices = _voiceServiceProvider.GetAvailableServices()
            };
            
            return SuccessResponse(result);
        }

        /// <summary>AI providers that have an API key configured (with their default model) and the default one.</summary>
        [HttpGet("ai-providers")]
        public IActionResult GetAiProviders()
        {
            return SuccessResponse(new
            {
                DefaultProvider = _aiServiceProvider.DefaultProvider,
                AvailableProviders = _aiServiceProvider.GetAvailableProviders()
            });
        }

        private static string ValidateAudioFile(IFormFile audioFile)
        {
            if (audioFile == null || audioFile.Length == 0)
            {
                return "Audio file is missing or empty";
            }

            if (audioFile.Length > MaxAudioUploadBytes)
            {
                return $"Audio file is too large. Maximum size is {MaxAudioUploadBytes / (1024 * 1024)} MB.";
            }

            // Content type is client-supplied, so this only rejects obvious misuse; the speech providers do the real decoding.
            var contentType = (audioFile.ContentType ?? string.Empty).Split(';')[0].Trim();
            var isAllowed = contentType.StartsWith("audio/", StringComparison.OrdinalIgnoreCase)
                || AllowedNonAudioContentTypes.Contains(contentType, StringComparer.OrdinalIgnoreCase);

            return isAllowed ? null : $"Unsupported audio type '{contentType}'. Upload an audio recording (e.g. audio/webm, audio/wav).";
        }
    }
} 