using Microsoft.AspNetCore.Mvc;
using VoxSpend.WebApi.Models.Common;
using VoxSpend.Core.DTOs;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Services.Voices;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using VoxSpend.Core.Interfaces.Voices;

namespace VoxSpend.WebApi.Controllers
{
    public class VoiceController : BaseController
    {
        private readonly VoskVoiceService _voskService;
        private readonly DeepgramVoiceService _deepgramService;
        private readonly IVoiceServiceProvider _voiceServiceProvider;
        private readonly ITransactionProcessingService _transactionProcessing;
        private readonly IConfiguration _configuration;

        public VoiceController(
            VoskVoiceService voskService,
            DeepgramVoiceService deepgramService,
            IVoiceServiceProvider voiceServiceProvider,
            ITransactionProcessingService transactionProcessing,
            IConfiguration configuration)
        {
            _transactionProcessing = transactionProcessing ?? throw new ArgumentNullException(nameof(transactionProcessing));
            _voskService = voskService ?? throw new ArgumentNullException(nameof(voskService));
            _deepgramService = deepgramService ?? throw new ArgumentNullException(nameof(deepgramService));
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

                // If no language specified, use the default from configuration
                if (string.IsNullOrEmpty(language))
                {
                    language = _configuration["VoiceSettings:DefaultLanguage"] ?? "en";
                }

                using var stream = audioFile.OpenReadStream();
                string transcription;
                
                // Select provider based on the parameter
                if (string.Equals(provider, "deepgram", StringComparison.OrdinalIgnoreCase))
                {
                    transcription = await _deepgramService.ConvertSpeechToTextAsync(stream, language);
                }
                else
                {
                    // Default to Vosk
                    transcription = await _voskService.ConvertSpeechToTextAsync(stream, language);
                }
                
                return SuccessResponse(transcription);
            }
            catch (Exception ex)
            {
                return HandleException(ex, "Error transcribing audio");
            }
        }

        [HttpPost("voice-to-transaction")]
        public async Task<IActionResult> ExtractTransactionDetails(IFormFile audioFile, [FromQuery] string language = null)
        {
            if (audioFile == null || audioFile.Length == 0)
            {
                return ErrorResponse("Audio file is missing or empty");
            }

            try
            {
                var userId = GetCurrentUserId();
                using var stream = audioFile.OpenReadStream();
                var result = await _transactionProcessing.ExtractMultipleTransactionsWithSpeechAsync(stream, userId, language);
                if(result == null || !result.Any())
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
    }
} 