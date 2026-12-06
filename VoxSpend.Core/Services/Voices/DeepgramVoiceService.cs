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

            // Get API key from configuration
            _apiKey = _configuration["DeepgramSettings:ApiKey"] ?? string.Empty;
            if (string.IsNullOrEmpty(_apiKey))
            {
                throw new InvalidOperationException("Deepgram API key is not configured. Please add 'DeepgramSettings:ApiKey' to your configuration.");
            }

            // Get Deepgram endpoint from configuration or use default
            _deepgramEndpoint = _configuration["DeepgramSettings:Endpoint"] ?? "https://api.deepgram.com/v1/listen";

            // Get model from configuration or use default
            _model = _configuration["DeepgramSettings:Model"] ?? "nova-2";

            // Get timeout from configuration or use default
            if (!int.TryParse(_configuration["DeepgramSettings:Timeout"], out _timeout))
            {
                _timeout = 120; // Default timeout in seconds
            }

            // Get default language from configuration or use English
            _defaultLanguage = _configuration["VoiceSettings:DefaultLanguage"] ?? "en";

            _logger.Info($"Initialized Deepgram service with endpoint: {_deepgramEndpoint}, model: {_model}");
        }

        public async Task<SpeechTranscriptionResult> ConvertSpeechToTextAsync(Stream audioStream, string? language = null)
        {
            try
            {
                if (audioStream == null || audioStream.Length == 0)
                {
                    throw new ArgumentException("Audio stream is empty or null", nameof(audioStream));
                }

                _logger.Info($"Processing audio stream with Deepgram: {audioStream.Length} bytes");

                string? deepgramLanguage = ToDeepgramLanguage(language);

                // Reset stream position to beginning
                audioStream.Position = 0;

                // Convert audio stream to byte array
                byte[] audioData;
                using (MemoryStream memoryStream = new MemoryStream())
                {
                    await audioStream.CopyToAsync(memoryStream);
                    audioData = memoryStream.ToArray();
                }

                // Create HTTP client with configured timeout
                using var httpClient = _httpClientFactory.CreateClient("Deepgram");
                httpClient.Timeout = TimeSpan.FromSeconds(_timeout);

                // Set up request headers
                httpClient.DefaultRequestHeaders.Add("Authorization", $"Token {_apiKey}");

                // Best Practice: For containerized audio (like WebM from browser), do NOT specify encoding/sample_rate.
                // Deepgram will auto-detect from the file header.
                // NOTE: do NOT set language= and detect_language=true together — they conflict.
                var queryParams = new List<string>
                {
                    $"model={_model}",
                    "punctuate=true",
                    "diarize=true",
                    "smart_format=true"
                };

                if (deepgramLanguage == null)
                {
                    queryParams.Add("detect_language=true");
                }
                else
                {
                    queryParams.Add($"language={deepgramLanguage}");
                }

                // Build the URL with query parameters
                string url = $"{_deepgramEndpoint}?{string.Join("&", queryParams)}";

                // Create content with appropriate headers
                var content = new ByteArrayContent(audioData);
                // Use application/octet-stream and let Deepgram inspect the file header (WebM/WAV)
                content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream"); 

                _logger.Info($"Sending request to Deepgram API (language: {deepgramLanguage ?? "auto-detect"}), model: {_model}, size: {audioData.Length} bytes");

                // Send request
                var response = await httpClient.PostAsync(url, content);

                // Process response
                if (response.IsSuccessStatusCode)
                {
                    string responseJson = await response.Content.ReadAsStringAsync();
                    _logger.Debug($"Deepgram response: {responseJson}");

                    // Parse the JSON response
                    using var responseDoc = JsonDocument.Parse(responseJson);

                    // Navigate to find the transcript
                    if (responseDoc.RootElement.TryGetProperty("results", out var results) &&
                        results.TryGetProperty("channels", out var channels) &&
                        channels.GetArrayLength() > 0 &&
                        channels[0].TryGetProperty("alternatives", out var alternatives) &&
                        alternatives.GetArrayLength() > 0 &&
                        alternatives[0].TryGetProperty("transcript", out var transcript))
                    {
                        string? transcriptionText = transcript.GetString();

                        // Log success
                        _logger.Info("Transcription successful, {Length} characters", transcriptionText?.Length ?? 0);

                        return SpeechTranscriptionResult.Succeeded(transcriptionText);
                    }
                    else
                    {
                        _logger.Warn("Could not parse transcript from Deepgram response");
                        return SpeechTranscriptionResult.Failed("Could not parse transcription result. The response format was unexpected.");
                    }
                }
                else
                {
                    string errorContent = await response.Content.ReadAsStringAsync();
                    _logger.Error($"Deepgram API error: {response.StatusCode}, {errorContent}");
                    return SpeechTranscriptionResult.Failed($"Error from speech recognition service: {response.StatusCode}");
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex, $"Error in Deepgram transcription: {ex.Message}");
                // More helpful error if ffmpeg is somehow still involved or if network fails
                return SpeechTranscriptionResult.Failed($"Error during speech recognition: {ex.Message}");
            }
        }

        /// <summary>
        /// Deepgram's language code for a requested language, or null to let Deepgram detect it ("auto" or nothing).
        /// Unknown languages fall back to English.
        /// </summary>
        internal static string? ToDeepgramLanguage(string? language)
        {
            if (string.IsNullOrEmpty(language) || string.Equals(language, "auto", StringComparison.OrdinalIgnoreCase))
                return null;

            return LanguageMap.TryGetValue(SpeechLanguages.Normalize(language) ?? language, out var code) ? code : "en-US";
        }
    }
}