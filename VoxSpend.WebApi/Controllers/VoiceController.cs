using Microsoft.AspNetCore.Mvc;
using VoxSpend.WebApi.Models.Common;
using VoxSpend.Core.DTOs;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Services.Voices;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using VoxSpend.Core.Interfaces.Voices;
using VoxSpend.Core.Interfaces.AI;

namespace VoxSpend.WebApi.Controllers
{
    public class VoiceController : BaseController
    {
        private readonly VoskVoiceService _voskService;
        private readonly DeepgramVoiceService _deepgramService;
        private readonly AzureSpeechVoiceService _azureService;
        private readonly IVoiceServiceProvider _voiceServiceProvider;
        private readonly ITransactionProcessingService _transactionProcessing;
        private readonly IConfiguration _configuration;
        private readonly IAiServiceProvider _aiServiceProvider;

        public VoiceController(
            VoskVoiceService voskService,
            DeepgramVoiceService deepgramService,
            AzureSpeechVoiceService azureService,
            IVoiceServiceProvider voiceServiceProvider,
            ITransactionProcessingService transactionProcessing,
            IConfiguration configuration,
            IAiServiceProvider aiServiceProvider)
        {
            _aiServiceProvider = aiServiceProvider ?? throw new ArgumentNullException(nameof(aiServiceProvider));
            _transactionProcessing = transactionProcessing ?? throw new ArgumentNullException(nameof(transactionProcessing));
            _voskService = voskService ?? throw new ArgumentNullException(nameof(voskService));
            _deepgramService = deepgramService ?? throw new ArgumentNullException(nameof(deepgramService));
            _azureService = azureService ?? throw new ArgumentNullException(nameof(azureService));
            _voiceServiceProvider = voiceServiceProvider ?? throw new ArgumentNullException(nameof(voiceServiceProvider));
            _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        }

        /// <summary>
        /// Converts voice audio to text using the specified provider
        /// </summary>
        /// <param name="audioFile">The audio file to transcribe</param>
        /// <param name="language">Optional language code (e.g., "en", "fr", "cn")</param>
        /// <param name="provider">Voice recognition provider to use (vosk or deepgram)</param>
        /// <returns>Transcribed text</returns>
        [HttpPost("transcribe")]
        public async Task<IActionResult> Transcribe(IFormFile audioFile, [FromQuery] string language = null, [FromQuery] string provider = null)
        {
            if (audioFile == null || audioFile.Length == 0)
            {
                return ErrorResponse("Audio file is missing or empty");
            }

            try
            {
                // If no provider specified, use the default from configuration
                if (string.IsNullOrEmpty(provider))
                {
                    provider = _configuration["VoiceSettings:DefaultProvider"] ?? "vosk";
                }

                // Normalize: pass null for "auto" so each service applies its own auto-detect logic
                string normalizedLanguage = string.IsNullOrEmpty(language) || string.Equals(language, "auto", StringComparison.OrdinalIgnoreCase)
                    ? null
                    : language;

                using var stream = audioFile.OpenReadStream();
                string transcription;

                if (string.Equals(provider, "deepgram", StringComparison.OrdinalIgnoreCase))
                {
                    transcription = await _deepgramService.ConvertSpeechToTextAsync(stream, normalizedLanguage);
                }
                else if (string.Equals(provider, "azure", StringComparison.OrdinalIgnoreCase))
                {
                    transcription = await _azureService.ConvertSpeechToTextAsync(stream, normalizedLanguage);
                }
                else
                {
                    // Default to Vosk (or configured default)
                    transcription = await _voskService.ConvertSpeechToTextAsync(stream, normalizedLanguage);
                }
                
                return SuccessResponse(transcription);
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
        public async Task<IActionResult> ExtractTransactionDetails(
            IFormFile audioFile,
            [FromQuery] string language = null,
            [FromQuery] string timeZone = null,
            [FromQuery] string aiProvider = null,
            [FromQuery] string aiModel = null)
        {
            if (audioFile == null || audioFile.Length == 0)
            {
                return ErrorResponse("Audio file is missing or empty");
            }

            try
            {
                string normalizedLanguage = string.IsNullOrEmpty(language) || string.Equals(language, "auto", StringComparison.OrdinalIgnoreCase)
                    ? null
                    : language;

                var userId = GetCurrentUserId();
                using var stream = audioFile.OpenReadStream();
                var result = await _transactionProcessing.ExtractFromSpeechAsync(
                    stream, userId, normalizedLanguage, timeZone, new AiSelection(aiProvider, aiModel));
                if (result.Count == 0)
                {
                    return ErrorResponse("Failed to extract transaction details. Could not understand the speech.");
                }

                return SuccessResponse(result);
            }
            catch (Exception ex)
            {
                return HandleException(ex, "Error extracting transaction details");
            }
        }

        /// <param name="AiProvider">Optional AI provider; defaults to AiSettings:DefaultProvider.</param>
        /// <param name="AiModel">Optional model name; only accepted when AiSettings:AllowRequestModelOverride is true.</param>
        public record TextToTransactionRequest(string Text, string? TimeZone, string? AiProvider = null, string? AiModel = null);

        /// <summary>Same as voice-to-transaction, for a typed note.</summary>
        [HttpPost("text-to-transaction")]
        public async Task<IActionResult> ExtractTransactionsFromText([FromBody] TextToTransactionRequest request)
        {
            if (string.IsNullOrWhiteSpace(request?.Text))
            {
                return ErrorResponse("Text is empty");
            }

            try
            {
                var result = await _transactionProcessing.ExtractFromTextAsync(
                    request.Text, GetCurrentUserId(), request.TimeZone, new AiSelection(request.AiProvider, request.AiModel));
                if (result.Count == 0)
                {
                    return ErrorResponse("No transaction found in the text.");
                }

                return SuccessResponse(result);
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
            var defaultProvider = _configuration["VoiceSettings:DefaultProvider"] ?? "vosk";
            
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
    }
} 