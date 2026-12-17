using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using FFMpegCore;
using Microsoft.Extensions.Configuration;
using NLog;
using Vosk;
using VoxSpend.Core.Interfaces.Voices;

namespace VoxSpend.Core.Services.Voices
{
    public class VoskVoiceService : IVoiceService
    {
        private readonly ILogger _logger;
        private readonly IConfiguration _configuration;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly string _modelsBasePath;
        private readonly bool _allowModelDownload;

        // Dictionary of supported languages and their model URLs
        private readonly Dictionary<string, string> _modelUrls = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            // Full models for better accuracy
            { "en", "https://alphacephei.com/vosk/models/vosk-model-en-us-0.22.zip" },
            { "cn", "https://alphacephei.com/vosk/models/vosk-model-cn-0.22.zip" },
            
            // Add more languages as needed
            { "fr", "https://alphacephei.com/vosk/models/vosk-model-fr-0.22.zip" },
            { "de", "https://alphacephei.com/vosk/models/vosk-model-de-0.21.zip" },
            { "es", "https://alphacephei.com/vosk/models/vosk-model-es-0.42.zip" },
            
            // Small model as fallback
            { "small", "https://alphacephei.com/vosk/models/vosk-model-small-en-us-0.15.zip" }
        };

        // Paths are case-sensitive on Linux: a case-insensitive prefix check would accept a sibling folder.
        private static readonly StringComparison PathComparison =
            OperatingSystem.IsWindows() || OperatingSystem.IsMacOS() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

        private static readonly ConcurrentDictionary<string, SemaphoreSlim> ModelDownloadLocks = new(StringComparer.OrdinalIgnoreCase);
        private readonly string _defaultLanguage;

        public VoskVoiceService(
            IConfiguration configuration,
            IHttpClientFactory httpClientFactory)
        {
            _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
            _httpClientFactory = httpClientFactory ?? throw new ArgumentNullException(nameof(httpClientFactory));
            _logger = LogManager.GetLogger(GetType().FullName);

            // Get model base path from configuration
            _modelsBasePath = _configuration["VoiceSettings:ModelsBasePath"] ??
                             Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "VoskModels");

            // Get default language from configuration, default to English
            _defaultLanguage = _configuration["VoiceSettings:DefaultLanguage"] ?? "en";
            _allowModelDownload = _configuration.GetValue("VoiceSettings:AllowModelDownload", false);

            // Ensure the base directory exists
            if (!Directory.Exists(_modelsBasePath))
            {
                Directory.CreateDirectory(_modelsBasePath);
            }
        }

        public async Task<SpeechTranscriptionResult> ConvertSpeechToTextAsync(Stream audioStream, string? language = null)
        {
            string? tempInputFile = null;
            string? tempOutputFile = null;

            try
            {
                if (audioStream == null || audioStream.Length == 0)
                {
                    throw new ArgumentException("Audio stream is empty or null", nameof(audioStream));
                }

                _logger.Debug("Processing audio stream of length: {Length} bytes", audioStream.Length);

                // Use the specified language or fall back to default ("small" is the internal fallback model).
                // Normalizing also keeps the code safe to use as a folder name below.
                language = ResolveModelLanguage(language, _defaultLanguage);

                // Get the appropriate model path for the language
                string modelPath = Path.Combine(_modelsBasePath, language);

                // Check if model exists
                if (!Directory.Exists(modelPath) || !Directory.GetFiles(modelPath, "*", SearchOption.AllDirectories).Any())
                {
                    if (!_allowModelDownload)
                    {
                        _logger.Warn("Vosk model not found for language '{Language}' and on-demand download is disabled.", language);
                        return SpeechTranscriptionResult.Failed("Speech recognition model is missing or unavailable.");
                    }

                    _logger.Info("Vosk model not found for language '{Language}'. Auto-downloading...", language);

                    var downloadResult = await EnsureModelExistsAsync(language);
                    if (!downloadResult)
                    {
                        _logger.Warn("Failed to download model for '{Language}'. Attempting to use small model as fallback.", language);

                        if (language != "small")
                        {
                            return await ConvertSpeechToTextAsync(audioStream, "small");
                        }

                        return SpeechTranscriptionResult.Failed("Could not transcribe audio. Speech recognition model could not be downloaded automatically.");
                    }
                }

                _logger.Info("Processing audio with Vosk using model for language '{Language}'", language);

                // TRANSCODING: Convert input audio (WebM/Opus/etc) to 16kHz Mono WAV (PCM)
                // Random name in the temp folder; CreateNew below fails instead of reusing an existing file
                var tempBase = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
                tempInputFile = tempBase + ".audio";
                tempOutputFile = tempBase + ".wav";

                // Save input stream to temp file
                using (var fileStream = new FileStream(tempInputFile, FileMode.CreateNew))
                {
                    audioStream.Position = 0;
                    await audioStream.CopyToAsync(fileStream);
                }

                _logger.Debug("Transcoding audio to 16kHz Mono WAV for Vosk...");

                try
                {
                    using var ffmpegCts = new CancellationTokenSource(TimeSpan.FromSeconds(45));
                    await FFMpegArguments
                        .FromFileInput(tempInputFile, false, options => options
                            .WithCustomArgument("-protocol_whitelist file"))
                        .OutputToFile(tempOutputFile, true, options => options
                            .WithCustomArgument("-vn -sn -dn")
                            .WithCustomArgument("-ar 16000")
                            .WithCustomArgument("-ac 1")
                            .WithCustomArgument("-t 180")
                            .WithCustomArgument("-fs 20971520")
                            .ForceFormat("wav"))
                        .CancellableThrough(ffmpegCts.Token)
                        .ProcessAsynchronously();

                    _logger.Debug("Transcoding successful");
                }
                catch (Exception ffmpegEx)
                {
                    _logger.Error(ffmpegEx, "FFMpeg transcoding failed for Vosk");
                    if (IsRiffWave(tempInputFile))
                    {
                        if (File.Exists(tempOutputFile)) File.Delete(tempOutputFile);
                        File.Copy(tempInputFile, tempOutputFile);
                    }
                    else
                    {
                        return SpeechTranscriptionResult.Failed("Could not convert the recording for speech recognition.");
                    }
                }

                // Read the transcoded file
                using (var processedStream = File.OpenRead(tempOutputFile))
                {
                    _logger.Debug("Processed audio length: {Length} bytes", processedStream.Length);

                    try
                    {
                        using (Model model = new Model(modelPath))
                        using (VoskRecognizer recognizer = new VoskRecognizer(model, 16000.0f))
                        {
                            recognizer.SetMaxAlternatives(0);
                            recognizer.SetWords(true);

                            byte[] buffer = new byte[4096];
                            int bytesRead;

                            string partialResult = string.Empty;

                            while ((bytesRead = await processedStream.ReadAsync(buffer, 0, buffer.Length)) > 0)
                            {
                                if (recognizer.AcceptWaveform(buffer, bytesRead))
                                {
                                    var resultJson = recognizer.Result();
                                    var resultObj = JsonSerializer.Deserialize<VoskResult>(resultJson);
                                    if (!string.IsNullOrEmpty(resultObj?.Text))
                                    {
                                        partialResult += resultObj.Text + " ";
                                    }
                                }
                            }

                            var finalResultJson = recognizer.FinalResult();
                            var finalResult = JsonSerializer.Deserialize<VoskResult>(finalResultJson);

                            string fullText = (partialResult + " " + (finalResult?.Text ?? "")).Trim();

                            _logger.Info("Transcription complete. Result length: {Length} characters", fullText.Length);

                            return SpeechTranscriptionResult.Succeeded(fullText);
                        }
                    }
                    catch (Exception modelEx)
                    {
                        _logger.Error(modelEx, "Error during speech recognition");
                        return SpeechTranscriptionResult.Failed(SpeechTranscriptionResult.UnexpectedErrorMessage);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error in ConvertSpeechToTextAsync");

                // The exception text stays in the log: it can name server paths or the FFmpeg setup
                if (ex.Message.Contains("model"))
                {
                    return SpeechTranscriptionResult.Failed("Speech recognition model is missing or invalid. Please try again later.");
                }

                return SpeechTranscriptionResult.Failed(SpeechTranscriptionResult.UnexpectedErrorMessage);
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

        private static bool IsRiffWave(string path)
        {
            var header = new byte[12];
            using var fs = File.OpenRead(path);
            return fs.Read(header, 0, header.Length) >= 12
                && header[0] == 'R' && header[1] == 'I' && header[2] == 'F' && header[3] == 'F'
                && header[8] == 'W' && header[9] == 'A' && header[10] == 'V' && header[11] == 'E';
        }

        private async Task<bool> EnsureModelExistsAsync(string language)
        {
            if (!_modelUrls.TryGetValue(language, out var modelUrl))
            {
                _logger.Warn("No model URL found for language '{Language}'. Using small English model as fallback.", language);
                language = "small";
                modelUrl = _modelUrls["small"];
            }

            string modelPath = Path.Combine(_modelsBasePath, language);
            var lockKey = $"{_modelsBasePath}::{language}";
            var semaphore = ModelDownloadLocks.GetOrAdd(lockKey, _ => new SemaphoreSlim(1, 1));
            await semaphore.WaitAsync();

            string? zipPath = null;
            string? tempExtractPath = null;

            try
            {
                if (Directory.Exists(modelPath) && Directory.GetFiles(modelPath, "*", SearchOption.AllDirectories).Any())
                {
                    _logger.Debug("Model for language '{Language}' already exists, skipping download", language);
                    return true;
                }

                zipPath = Path.Combine(_modelsBasePath, $"{language}.{Guid.NewGuid():N}.zip");
                tempExtractPath = Path.Combine(_modelsBasePath, $"temp_{language}_{Guid.NewGuid():N}");

                _logger.Info("Downloading model for language '{Language}' from {ModelUrl}", language, modelUrl);
                await DownloadToFileAsync(modelUrl, zipPath);

                var expectedSha256 = _configuration[$"VoiceSettings:ModelSha256:{language}"];
                if (!string.IsNullOrWhiteSpace(expectedSha256) && !await VerifyFileSha256Async(zipPath, expectedSha256))
                {
                    _logger.Error("SHA-256 checksum mismatch for downloaded model '{Language}'", language);
                    return false;
                }

                if (!InstallModel(zipPath, tempExtractPath, modelPath))
                {
                    _logger.Error("Failed to extract model directory for language '{Language}'", language);
                    return false;
                }

                _logger.Info("Model extracted for language '{Language}'", language);
                return true;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error downloading model for language '{Language}'", language);
                return false;
            }
            finally
            {
                try
                {
                    if (tempExtractPath != null && Directory.Exists(tempExtractPath))
                        Directory.Delete(tempExtractPath, true);
                    if (zipPath != null && File.Exists(zipPath))
                        File.Delete(zipPath);
                }
                catch (Exception cleanupEx)
                {
                    _logger.Warn(cleanupEx, "Failed to clean up temporary model download files");
                }
                semaphore.Release();
            }
        }

        /// <summary>Streams the model archive to <paramref name="path"/>, logging progress every 10%.</summary>
        private async Task DownloadToFileAsync(string url, string path)
        {
            using var httpClient = _httpClientFactory.CreateClient("VoskDownload");
            httpClient.Timeout = TimeSpan.FromMinutes(20);

            using var response = await httpClient.GetAsync(url, HttpCompletionOption.ResponseHeadersRead);
            response.EnsureSuccessStatusCode();

            var totalBytes = response.Content.Headers.ContentLength ?? -1L;
            var progressStep = totalBytes >= 10 ? totalBytes / 10 : 0;

            await using var fileStream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None);
            await using var downloadStream = await response.Content.ReadAsStreamAsync();
            var buffer = new byte[8192];
            int bytesRead;
            var totalBytesRead = 0L;
            while ((bytesRead = await downloadStream.ReadAsync(buffer)) > 0)
            {
                await fileStream.WriteAsync(buffer.AsMemory(0, bytesRead));
                totalBytesRead += bytesRead;
                if (progressStep > 0 && totalBytesRead % progressStep < buffer.Length)
                {
                    _logger.Debug("Download progress: {Progress}%", (int)(totalBytesRead * 100 / totalBytes));
                }
            }
        }

        private static async Task<bool> VerifyFileSha256Async(string filePath, string expectedSha256)
        {
            await using var stream = File.OpenRead(filePath);
            var hash = await SHA256.HashDataAsync(stream);
            return string.Equals(Convert.ToHexString(hash), expectedSha256.Trim(), StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Safely unpacks the archive (guarding against path traversal and excessive uncompressed size)
        /// and moves its top folder to <paramref name="modelPath"/> (replacing any old copy).
        /// False when the archive holds no folder.
        /// </summary>
        private static bool InstallModel(string zipPath, string tempExtractPath, string modelPath)
        {
            const long maxExtractedBytes = 3L * 1024 * 1024 * 1024;
            Directory.CreateDirectory(tempExtractPath);

            var extractRoot = Path.GetFullPath(tempExtractPath);
            var extractRootWithSep = extractRoot.EndsWith(Path.DirectorySeparatorChar)
                ? extractRoot
                : extractRoot + Path.DirectorySeparatorChar;

            long totalExtractedBytes = 0;
            var buffer = new byte[81920];

            using (var archive = ZipFile.OpenRead(zipPath))
            {
                foreach (var entry in archive.Entries)
                {
                    var destinationPath = Path.GetFullPath(Path.Combine(extractRoot, entry.FullName));
                    if (!destinationPath.Equals(extractRoot, PathComparison)
                        && !destinationPath.StartsWith(extractRootWithSep, PathComparison))
                    {
                        throw new InvalidDataException($"Zip entry escapes target directory: '{entry.FullName}'.");
                    }

                    if (string.IsNullOrEmpty(entry.Name))
                    {
                        Directory.CreateDirectory(destinationPath);
                        continue;
                    }

                    var parentDir = Path.GetDirectoryName(destinationPath);
                    if (!string.IsNullOrEmpty(parentDir))
                        Directory.CreateDirectory(parentDir);

                    using var entryStream = entry.Open();
                    using var outputStream = new FileStream(destinationPath, FileMode.Create, FileAccess.Write, FileShare.None);
                    int read;
                    while ((read = entryStream.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        totalExtractedBytes += read;
                        if (totalExtractedBytes > maxExtractedBytes)
                            throw new InvalidDataException("Model archive exceeds the maximum permitted extracted size.");
                        outputStream.Write(buffer, 0, read);
                    }
                }
            }

            var extractedModelDir = Directory.GetDirectories(extractRoot).FirstOrDefault();
            if (extractedModelDir == null)
                return false;

            if (Directory.Exists(modelPath))
                Directory.Delete(modelPath, true);

            Directory.Move(extractedModelDir, modelPath);
            return true;
        }

        // Helper class to deserialize Vosk JSON response (lowercase keys from native recognizer)
        private sealed class VoskResult
        {
            [JsonPropertyName("text")]
            public string Text { get; set; } = string.Empty;

            [JsonPropertyName("result")]
            public List<WordInfo> Result { get; set; } = new List<WordInfo>();

            public sealed class WordInfo
            {
                [JsonPropertyName("conf")]
                public double Conf { get; set; }

                [JsonPropertyName("end")]
                public double End { get; set; }

                [JsonPropertyName("start")]
                public double Start { get; set; }

                [JsonPropertyName("word")]
                public string Word { get; set; } = string.Empty;
            }
        }

        /// <summary>
        /// The model folder for a requested language: "small" (the fallback model) as is, otherwise the
        /// resolved app code. Vosk has no Traditional Chinese model, so "tw" uses the Mandarin one.
        /// </summary>
        internal static string ResolveModelLanguage(string? language, string defaultLanguage)
        {
            if (string.Equals(language, "small", StringComparison.OrdinalIgnoreCase))
                return "small";

            var resolved = SpeechLanguages.Resolve(language, defaultLanguage);
            return resolved == SpeechLanguages.ChineseTraditional ? SpeechLanguages.ChineseSimplified : resolved;
        }
    }
}
