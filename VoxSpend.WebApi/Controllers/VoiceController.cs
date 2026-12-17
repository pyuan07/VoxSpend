using Microsoft.AspNetCore.RateLimiting;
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
                var voiceService = _voiceServiceProvider.GetService(provider);
                using var stream = audioFile.OpenReadStream();
                var transcription = await voiceService.ConvertSpeechToTextAsync(stream, NormalizeLanguage(language));

                if (!transcription.IsSuccess)
                {
                    return ErrorResponse(transcription.ErrorMessage ?? SpeechTranscriptionResult.NoSpeechMessage);
                }

                return SuccessResponse<string>(transcription.Transcript!);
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
                var userId = GetCurrentUserId();
                using var stream = audioFile.OpenReadStream();
                var transactions = await _transactionProcessing.ExtractFromSpeechAsync(
                    stream, userId, NormalizeLanguage(language), timeZone, new AiSelection(aiProvider, aiModel), accountId, audioFile.ContentType, HttpContext.RequestAborted);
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

        /// <summary>"auto" or nothing means null, so each voice service applies its own default or auto-detection.</summary>
        private static string? NormalizeLanguage(string? language)
        {
            if (string.IsNullOrWhiteSpace(language))
                return null;

            var trimmed = language.Trim();
            return string.Equals(trimmed, "auto", StringComparison.OrdinalIgnoreCase) ? null : trimmed;
        }

        private static string? ValidateAudioFile(IFormFile audioFile)
        {
            if (audioFile == null || audioFile.Length == 0)
            {
                return "Audio file is missing or empty";
            }

            if (audioFile.Length > MaxAudioUploadBytes)
            {
                return $"Audio file is too large. Maximum size is {MaxAudioUploadBytes / (1024 * 1024)} MB.";
            }

            var contentType = (audioFile.ContentType ?? string.Empty).Split(';')[0].Trim();
            var isAllowed = contentType.StartsWith("audio/", StringComparison.OrdinalIgnoreCase)
                || AllowedNonAudioContentTypes.Contains(contentType, StringComparer.OrdinalIgnoreCase);

            if (!isAllowed)
            {
                return $"Unsupported audio type '{contentType}'. Upload an audio recording (e.g. audio/webm, audio/wav).";
            }

            Span<byte> header = stackalloc byte[12];
            int bytesRead;
            using (var stream = audioFile.OpenReadStream())
            {
                bytesRead = ReadHeader(stream, header);
            }

            if (!HasValidAudioSignature(header[..bytesRead]))
            {
                return "Unsupported or unrecognized audio file format.";
            }

            return null;
        }

        private static int ReadHeader(Stream stream, Span<byte> destination)
        {
            var total = 0;
            while (total < destination.Length)
            {
                var read = stream.Read(destination[total..]);
                if (read == 0)
                    break;
                total += read;
            }
            return total;
        }

        private static bool HasValidAudioSignature(ReadOnlySpan<byte> header)
        {
            if (header.Length < 4)
                return false;

            // WebM / Matroska (EBML)
            if (header[0] == 0x1A && header[1] == 0x45 && header[2] == 0xDF && header[3] == 0xA3)
                return true;

            // RIFF / WAVE
            if (header.Length >= 12
                && header[0] == 'R' && header[1] == 'I' && header[2] == 'F' && header[3] == 'F'
                && header[8] == 'W' && header[9] == 'A' && header[10] == 'V' && header[11] == 'E')
                return true;

            // Ogg (Opus / Vorbis)
            if (header[0] == 'O' && header[1] == 'g' && header[2] == 'g' && header[3] == 'S')
                return true;

            // FLAC
            if (header[0] == 'f' && header[1] == 'L' && header[2] == 'a' && header[3] == 'C')
                return true;

            // MP3 (ID3 tag or valid 4-byte MPEG audio frame header)
            if ((header[0] == 'I' && header[1] == 'D' && header[2] == '3')
                || IsValidMpegFrameHeader(header))
                return true;

            // MP4 / M4A (ftyp box)
            if (header.Length >= 8 && header[4] == 'f' && header[5] == 't' && header[6] == 'y' && header[7] == 'p')
                return true;

            return false;
        }

        private static bool IsValidMpegFrameHeader(ReadOnlySpan<byte> header)
        {
            if (header.Length < 4)
                return false;

            // 11-bit frame sync
            if (header[0] != 0xFF || (header[1] & 0xE0) != 0xE0)
                return false;

            // MPEG Audio version ID must not be reserved (01 = 0x08)
            if ((header[1] & 0x18) == 0x08)
                return false;

            // Layer description must not be reserved (00 = 0x00)
            if ((header[1] & 0x06) == 0x00)
                return false;

            // Bitrate index must not be bad/invalid (1111 = 0xF0)
            if ((header[2] & 0xF0) == 0xF0)
                return false;

            // Sampling rate index must not be reserved (11 = 0x0C)
            if ((header[2] & 0x0C) == 0x0C)
                return false;

            return true;
        }
    }
}