using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading.Tasks;
using FFMpegCore;
using Microsoft.Extensions.Configuration;
using NLog;
using VoxSpend.Core.Interfaces.Voices;

namespace VoxSpend.Core.Services.Voices
{
    public class AzureSpeechVoiceService : IVoiceService
    {
        private readonly ILogger _logger;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly string _subscriptionKey;
        private readonly string _region;
        private readonly string _defaultLanguage;
        private readonly int _timeout;

        private readonly Dictionary<string, string> _languageMap = new(StringComparer.OrdinalIgnoreCase)
        {
            { "en", "en-US" },
            { "cn", "zh-CN" },
            { "fr", "fr-FR" },
            { "de", "de-DE" },
            { "es", "es-ES" }
        };

        public AzureSpeechVoiceService(
            IConfiguration configuration,
            IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory ?? throw new ArgumentNullException(nameof(httpClientFactory));
            _logger = LogManager.GetLogger(GetType().FullName);

            _subscriptionKey = configuration["AzureSpeechSettings:SubscriptionKey"]
                ?? throw new InvalidOperationException("AzureSpeechSettings:SubscriptionKey is not configured.");

            _region = configuration["AzureSpeechSettings:Region"]
                ?? throw new InvalidOperationException("AzureSpeechSettings:Region is not configured.");

            _defaultLanguage = configuration["VoiceSettings:DefaultLanguage"] ?? "en";

            if (!int.TryParse(configuration["AzureSpeechSettings:Timeout"], out _timeout))
                _timeout = 120;

            _logger.Info($"Initialized Azure Speech service with region: {_region}");
        }

        public async Task<SpeechTranscriptionResult> ConvertSpeechToTextAsync(Stream audioStream, string language = null)
        {
            string tempInputFile = null;
            string tempOutputFile = null;

            try
            {
                if (audioStream == null || audioStream.Length == 0)
                    throw new ArgumentException("Audio stream is empty or null", nameof(audioStream));

                _logger.Info($"Processing audio stream with Azure Speech: {audioStream.Length} bytes");

                // Azure short-audio REST API does not support language auto-detection;
                // fall back to configured default when "auto" is requested.
                bool autoDetect = string.IsNullOrEmpty(language) || string.Equals(language, "auto", StringComparison.OrdinalIgnoreCase);
                string requestedLanguage = autoDetect ? _defaultLanguage : language;
                if (autoDetect)
                    _logger.Info("Azure Speech does not support REST-based auto-detection; using configured default language");

                if (!_languageMap.TryGetValue(requestedLanguage, out string locale))
                {
                    _logger.Warn($"Language '{requestedLanguage}' not in map, falling back to en-US");
                    locale = "en-US";
                }

                // Azure short-audio REST API requires 16kHz mono PCM WAV
                // Random name in the temp folder; CreateNew below fails instead of reusing an existing file
                var tempBase = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
                tempInputFile = tempBase + ".audio";
                tempOutputFile = tempBase + ".wav";

                using (var fs = new FileStream(tempInputFile, FileMode.CreateNew))
                {
                    audioStream.Position = 0;
                    await audioStream.CopyToAsync(fs);
                }

                _logger.Info("Transcoding audio to 16kHz mono WAV for Azure Speech...");
                try
                {
                    await FFMpegArguments
                        .FromFileInput(tempInputFile)
                        .OutputToFile(tempOutputFile, true, options => options
                            .WithCustomArgument("-ar 16000")
                            .WithCustomArgument("-ac 1")
                            .ForceFormat("wav"))
                        .ProcessAsynchronously();
                }
                catch (Exception ffmpegEx)
                {
                    _logger.Error(ffmpegEx, "FFMpeg transcoding failed, attempting to use original file");
                    if (File.Exists(tempOutputFile)) File.Delete(tempOutputFile);
                    File.Copy(tempInputFile, tempOutputFile);
                }

                byte[] wavBytes = await File.ReadAllBytesAsync(tempOutputFile);

                string endpoint = $"https://{_region}.stt.speech.microsoft.com/speech/recognition/conversation/cognitiveservices/v1" +
                                  $"?language={locale}&format=simple";

                using var httpClient = _httpClientFactory.CreateClient("AzureSpeech");
                httpClient.Timeout = TimeSpan.FromSeconds(_timeout);
                httpClient.DefaultRequestHeaders.Add("Ocp-Apim-Subscription-Key", _subscriptionKey);

                var content = new ByteArrayContent(wavBytes);
                content.Headers.ContentType = new MediaTypeHeaderValue("audio/wav");
                content.Headers.Add("codecs", "audio/pcm");

                _logger.Info($"Sending {wavBytes.Length} bytes to Azure Speech ({locale})");

                var response = await httpClient.PostAsync(endpoint, content);

                if (response.IsSuccessStatusCode)
                {
                    string json = await response.Content.ReadAsStringAsync();
                    _logger.Debug($"Azure Speech response: {json}");

                    using var doc = JsonDocument.Parse(json);
                    if (doc.RootElement.TryGetProperty("RecognitionStatus", out var status) &&
                        status.GetString() == "Success" &&
                        doc.RootElement.TryGetProperty("DisplayText", out var displayText))
                    {
                        string text = displayText.GetString();
                        _logger.Info($"Transcription successful: {text?.Length} characters");
                        return SpeechTranscriptionResult.Succeeded(text);
                    }

                    if (doc.RootElement.TryGetProperty("RecognitionStatus", out var failStatus))
                    {
                        _logger.Warn($"Azure Speech recognition status: {failStatus.GetString()}");
                        return SpeechTranscriptionResult.NoSpeechDetected();
                    }

                    _logger.Warn("Unexpected Azure Speech response format");
                    return SpeechTranscriptionResult.Failed("Could not parse transcription result.");
                }
                else
                {
                    string error = await response.Content.ReadAsStringAsync();
                    _logger.Error($"Azure Speech API error: {response.StatusCode}, {error}");
                    return SpeechTranscriptionResult.Failed($"Error from Azure Speech service: {response.StatusCode}");
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex, $"Error in Azure Speech transcription: {ex.Message}");
                return SpeechTranscriptionResult.Failed($"Error during speech recognition: {ex.Message}");
            }
            finally
            {
                try
                {
                    if (tempInputFile != null && File.Exists(tempInputFile)) File.Delete(tempInputFile);
                    if (tempOutputFile != null && File.Exists(tempOutputFile)) File.Delete(tempOutputFile);
                }
                catch (Exception cleanupEx)
                {
                    _logger.Warn(cleanupEx, "Failed to clean up temporary audio files");
                }
            }
        }
    }
}
