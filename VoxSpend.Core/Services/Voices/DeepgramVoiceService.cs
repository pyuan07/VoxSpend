using System;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Collections.Generic;
using Microsoft.Extensions.Configuration;
using NLog;
using VoxSpend.Core.Interfaces.Voices;

namespace VoxSpend.Core.Services.Voices
{
    public class DeepgramVoiceService : IVoiceService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger _logger;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly string _defaultLanguage;
        private readonly string _apiKey;
        private readonly string _deepgramEndpoint;
        private readonly string _model;
        private readonly int _timeout;
        private readonly bool _isConfigured;

        /// <summary>Our language codes mapped to Deepgram's.</summary>
        private static readonly Dictionary<string, string> LanguageMap = new(StringComparer.OrdinalIgnoreCase)
        {
            { "en", "en-US" },
            { "cn", "zh-CN" },
            { "tw", "zh-TW" },
            { "fr", "fr" },
            { "de", "de" },
            { "es", "es" }
        };

        public DeepgramVoiceService(
            IConfiguration configuration,
            IHttpClientFactory httpClientFactory)
        {
            _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
            _httpClientFactory = httpClientFactory ?? throw new ArgumentNullException(nameof(httpClientFactory));
            _logger = LogManager.GetLogger(GetType().FullName);

            _apiKey = _configuration["DeepgramSettings:ApiKey"] ?? string.Empty;
            _isConfigured = !string.IsNullOrWhiteSpace(_apiKey)
                && !_apiKey.TrimStart().StartsWith("PLACEHOLDER", StringComparison.OrdinalIgnoreCase)
                && !_apiKey.Contains("${", StringComparison.Ordinal);
            if (!_isConfigured)
            {
                _logger.Warn("DeepgramSettings:ApiKey is not configured; Deepgram transcription requests will fail.");
            }

            _deepgramEndpoint = _configuration["DeepgramSettings:Endpoint"] ?? "https://api.deepgram.com/v1/listen";
            _model = _configuration["DeepgramSettings:Model"] ?? "nova-2";

            if (!int.TryParse(_configuration["DeepgramSettings:Timeout"], out _timeout) || _timeout <= 0)
            {
                _timeout = 120;
            }

            _defaultLanguage = _configuration["VoiceSettings:DefaultLanguage"] ?? "en";

            _logger.Info("Initialized Deepgram service with model {Model}", _model);
        }

        public async Task<SpeechTranscriptionResult> ConvertSpeechToTextAsync(Stream audioStream, string? language = null)
        {
            try
            {
                if (audioStream == null || audioStream.Length == 0)
                {
                    throw new ArgumentException("Audio stream is empty or null", nameof(audioStream));
                }

                if (!_isConfigured)
                {
                    return SpeechTranscriptionResult.Failed("Deepgram is not configured on the server.");
                }

                _logger.Info("Processing audio stream with Deepgram: {Length} bytes", audioStream.Length);

                string? deepgramLanguage = ToDeepgramLanguage(language, _defaultLanguage);

                audioStream.Position = 0;
                byte[] audioData;
                using (MemoryStream memoryStream = new MemoryStream())
                {
                    await audioStream.CopyToAsync(memoryStream);
                    audioData = memoryStream.ToArray();
                }

                var result = await TranscribeAsync(audioData, deepgramLanguage);

                // Auto-detection often picks the wrong language for a short Mandarin clip and then hears nothing.
                // Try once more in the configured default language before telling the user no speech was found.
                if (deepgramLanguage == null && result.Status == SpeechTranscriptionStatus.NoSpeech)
                {
                    var fallbackLanguage = ToDeepgramLanguage(_defaultLanguage) ?? "en-US";
                    _logger.Info("Deepgram auto-detect returned no speech; retrying with default language {Language}", fallbackLanguage);
                    result = await TranscribeAsync(audioData, fallbackLanguage);
                }

                return result;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error in Deepgram transcription");
                return SpeechTranscriptionResult.Failed(SpeechTranscriptionResult.UnexpectedErrorMessage);
            }
        }

        /// <summary>One Deepgram request: in <paramref name="deepgramLanguage"/>, or detecting the language when null.</summary>
        private async Task<SpeechTranscriptionResult> TranscribeAsync(byte[] audioData, string? deepgramLanguage)
        {
            using var httpClient = _httpClientFactory.CreateClient("Deepgram");
            httpClient.Timeout = TimeSpan.FromSeconds(_timeout);
            httpClient.DefaultRequestHeaders.Add("Authorization", $"Token {_apiKey}");

            // For containerized audio (WebM from the browser) do NOT specify encoding/sample_rate:
            // Deepgram detects them from the file header.
            // Do NOT set language= and detect_language=true together; they conflict.
            var queryParams = new List<string>
            {
                $"model={Uri.EscapeDataString(_model)}",
                "punctuate=true",
                "diarize=true",
                "smart_format=true",
                deepgramLanguage == null ? "detect_language=true" : $"language={Uri.EscapeDataString(deepgramLanguage)}"
            };
            string url = $"{_deepgramEndpoint}?{string.Join("&", queryParams)}";

            using var content = new ByteArrayContent(audioData);
            content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");

            _logger.Info("Sending request to Deepgram API (language: {Language}, model: {Model}, size: {Length} bytes)",
                deepgramLanguage ?? "auto-detect", _model, audioData.Length);

            using var response = await httpClient.PostAsync(url, content);
            if (!response.IsSuccessStatusCode)
            {
                _logger.Error("Deepgram API error: {StatusCode}", response.StatusCode);
                return SpeechTranscriptionResult.Failed($"Error from speech recognition service: {response.StatusCode}");
            }

            string responseJson = await response.Content.ReadAsStringAsync();
            using var responseDoc = JsonDocument.Parse(responseJson);

            if (responseDoc.RootElement.TryGetProperty("results", out var results) &&
                results.TryGetProperty("channels", out var channels) &&
                channels.ValueKind == JsonValueKind.Array &&
                channels.GetArrayLength() > 0 &&
                channels[0].TryGetProperty("alternatives", out var alternatives) &&
                alternatives.ValueKind == JsonValueKind.Array &&
                alternatives.GetArrayLength() > 0 &&
                alternatives[0].TryGetProperty("transcript", out var transcript))
            {
                string? transcriptionText = transcript.ValueKind == JsonValueKind.String ? transcript.GetString() : null;
                _logger.Info("Transcription successful, {Length} characters", transcriptionText?.Length ?? 0);

                if (string.IsNullOrWhiteSpace(transcriptionText))
                    LogEmptyTranscript(responseDoc.RootElement, channels[0]);

                return SpeechTranscriptionResult.Succeeded(transcriptionText);
            }

            _logger.Warn("Could not parse transcript from Deepgram response");
            return SpeechTranscriptionResult.Failed("Could not parse transcription result. The response format was unexpected.");
        }

        /// <summary>
        /// Why Deepgram heard nothing: the language it detected, how sure it was and how long the audio was.
        /// Never the transcript or audio (personal financial data).
        /// </summary>
        private void LogEmptyTranscript(JsonElement root, JsonElement channel)
        {
            string detected = channel.TryGetProperty("detected_language", out var lang) && lang.ValueKind == JsonValueKind.String
                ? lang.GetString() ?? "?"
                : "n/a";
            string languageConfidence = channel.TryGetProperty("language_confidence", out var lc) && lc.ValueKind == JsonValueKind.Number
                ? lc.GetDouble().ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)
                : "n/a";
            string duration = root.TryGetProperty("metadata", out var metadata)
                && metadata.TryGetProperty("duration", out var d) && d.ValueKind == JsonValueKind.Number
                ? d.GetDouble().ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)
                : "n/a";

            _logger.Warn("Deepgram returned an empty transcript (detected language: {Language}, language confidence: {Confidence}, audio duration: {Duration}s)",
                detected, languageConfidence, duration);
        }

        /// <summary>
        /// Deepgram's language code for a requested language, or null to let Deepgram detect it ("auto" or nothing).
        /// Unknown languages fall back to the configured default language (or English).
        /// </summary>
        internal static string? ToDeepgramLanguage(string? language, string? fallbackLanguage = "en")
        {
            if (string.IsNullOrWhiteSpace(language))
                return null;

            var trimmed = language.Trim();
            if (string.Equals(trimmed, "auto", StringComparison.OrdinalIgnoreCase))
                return null;

            if (LanguageMap.TryGetValue(SpeechLanguages.Normalize(trimmed) ?? trimmed, out var code))
                return code;

            if (!string.IsNullOrWhiteSpace(fallbackLanguage))
            {
                var fb = fallbackLanguage.Trim();
                if (LanguageMap.TryGetValue(SpeechLanguages.Normalize(fb) ?? fb, out var fallbackCode))
                    return fallbackCode;
            }

            return "en-US";
        }
    }
}