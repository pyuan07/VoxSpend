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
        private readonly bool _isConfigured;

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

            _defaultLanguage = configuration["VoiceSettings:DefaultLanguage"] ?? SpeechLanguages.English;

            // A PLACEHOLDER_… or unresolved ${…} key would only fail with 401 on every request
            _isConfigured = !string.IsNullOrWhiteSpace(_subscriptionKey)
                && !_subscriptionKey.StartsWith("PLACEHOLDER", StringComparison.OrdinalIgnoreCase)
                && !_subscriptionKey.Contains("${");
            if (!_isConfigured)
                _logger.Error("AzureSpeechSettings:SubscriptionKey is not set (env: AzureSpeechSettings__SubscriptionKey or AZURE_SPEECH_KEY); Azure Speech requests will fail.");

            if (!int.TryParse(configuration["AzureSpeechSettings:Timeout"], out _timeout))
                _timeout = 120;

            _logger.Info($"Initialized Azure Speech service with region: {_region}");
        }

        public async Task<SpeechTranscriptionResult> ConvertSpeechToTextAsync(Stream audioStream, string? language = null)
        {
            string? tempInputFile = null;
            string? tempOutputFile = null;

            try
            {
                if (audioStream == null || audioStream.Length == 0)
                    throw new ArgumentException("Audio stream is empty or null", nameof(audioStream));

                _logger.Info($"Processing audio stream with Azure Speech: {audioStream.Length} bytes");

                if (!_isConfigured)
                    return SpeechTranscriptionResult.Failed("Azure Speech is not configured on the server.");

                // The short-audio REST API cannot detect the language, so "auto" (null) and unsupported
                // codes use VoiceSettings:DefaultLanguage.
                string locale = SpeechLanguages.ToLocale(SpeechLanguages.Resolve(language, _defaultLanguage));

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
                    _logger.Error(ffmpegEx, "FFMpeg transcoding failed (is ffmpeg installed, or FFMpeg:BinaryFolder set?)");
                    if (File.Exists(tempOutputFile)) File.Delete(tempOutputFile);
                }

                string audioContentType = "audio/wav; codecs=audio/pcm; samplerate=16000";
                string audioFile = tempOutputFile;
                if (!File.Exists(tempOutputFile) || new FileInfo(tempOutputFile).Length == 0)
                {
                    // Without FFmpeg, only the formats the REST API accepts as-is can be sent
                    var directContentType = DetectDirectContentType(tempInputFile);
                    if (directContentType == null)
                        return SpeechTranscriptionResult.Failed("Could not convert the recording for Azure Speech (audio converter unavailable).");
                    audioContentType = directContentType;
                    audioFile = tempInputFile;
                }

                byte[] audioBytes = await File.ReadAllBytesAsync(audioFile);

                string endpoint = $"https://{_region}.stt.speech.microsoft.com/speech/recognition/conversation/cognitiveservices/v1" +
                                  $"?language={locale}&format=simple";

                using var httpClient = _httpClientFactory.CreateClient("AzureSpeech");
                httpClient.Timeout = TimeSpan.FromSeconds(_timeout);
                httpClient.DefaultRequestHeaders.Add("Ocp-Apim-Subscription-Key", _subscriptionKey);

                var content = new ByteArrayContent(audioBytes);
                content.Headers.TryAddWithoutValidation("Content-Type", audioContentType);

                _logger.Info($"Sending {audioBytes.Length} bytes to Azure Speech ({locale})");

                var response = await httpClient.PostAsync(endpoint, content);

                if (response.IsSuccessStatusCode)
                {
                    string json = await response.Content.ReadAsStringAsync();
    
                    using var doc = JsonDocument.Parse(json);
                    if (doc.RootElement.TryGetProperty("RecognitionStatus", out var status) &&
                        status.GetString() == "Success" &&
                        doc.RootElement.TryGetProperty("DisplayText", out var displayText))
                    {
                        string? text = displayText.GetString();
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

        /// <summary>
        /// The Content-Type for a file the short-audio REST API accepts without transcoding
        /// (WAV, or Ogg/Opus as Firefox records it), or null for anything else (WebM, MP4, ...).
        /// </summary>
        internal static string? DetectDirectContentType(string path)
        {
            var header = new byte[12];
            int read;
            using (var fs = File.OpenRead(path))
                read = fs.Read(header, 0, header.Length);

            if (read >= 4 && header[0] == 'O' && header[1] == 'g' && header[2] == 'g' && header[3] == 'S')
                return "audio/ogg; codecs=opus";

            if (read >= 12 && header[0] == 'R' && header[1] == 'I' && header[2] == 'F' && header[3] == 'F'
                && header[8] == 'W' && header[9] == 'A' && header[10] == 'V' && header[11] == 'E')
                return "audio/wav; codecs=audio/pcm";

            return null;
        }
    }
}
