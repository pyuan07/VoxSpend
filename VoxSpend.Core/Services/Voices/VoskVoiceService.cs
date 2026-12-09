using System;
using System.IO;
using System.Net.Http;
using System.IO.Compression;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using NLog;
using Vosk;
using System.Text.Json;
using System.Collections.Generic;
using VoxSpend.Core.Interfaces.Voices;
using FFMpegCore;

namespace VoxSpend.Core.Services.Voices
{
    public class VoskVoiceService : IVoiceService
    {
        private readonly ILogger _logger;
        private readonly IConfiguration _configuration;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly string _modelsBasePath;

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

        private readonly object _modelDownloadLock = new object();
        private bool _isDownloadingModel = false;
        private string _defaultLanguage;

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

                _logger.Info($"Processing audio stream of length: {audioStream.Length} bytes");

                // Use the specified language or fall back to default ("small" is the internal fallback model).
                // Normalizing also keeps the code safe to use as a folder name below.
                language = ResolveModelLanguage(language, _defaultLanguage);

                // Get the appropriate model path for the language
                string modelPath = Path.Combine(_modelsBasePath, language);

                // Check if model exists
                if (!Directory.Exists(modelPath) || !Directory.GetFiles(modelPath, "*", SearchOption.AllDirectories).Any())
                {
                    _logger.Info($"Vosk model not found for language '{language}'. Auto-downloading...");

                    // Auto-download the model for the specified language
                    var downloadResult = await EnsureModelExistsAsync(language);

                    if (!downloadResult)
                    {
                        _logger.Warn($"Failed to download model for '{language}'. Attempting to use small model as fallback.");

                        // Try to use small model as fallback if the main language model fails
                        if (language != "small")
                        {
                            return await ConvertSpeechToTextAsync(audioStream, "small");
                        }

                        return SpeechTranscriptionResult.Failed("Could not transcribe audio. Speech recognition model could not be downloaded automatically.");
                    }
                }

                _logger.Info($"Processing audio with Vosk using model for language '{language}' at {modelPath}");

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

                _logger.Info($"Transcoding audio from {tempInputFile} to {tempOutputFile} (16kHz Mono WAV)...");

                try 
                {
                    // Use FFMpeg to convert to 16kHz mono WAV
                    // This requires ffmpeg to be in PATH or configured in FFMpegCore
                    await FFMpegArguments
                        .FromFileInput(tempInputFile)
                        .OutputToFile(tempOutputFile, true, options => options
                            .WithCustomArgument("-ar 16000")
                            .WithCustomArgument("-ac 1")
                            .ForceFormat("wav"))
                        .ProcessAsynchronously();
                    
                    _logger.Info("Transcoding successful");
                }
                catch (Exception ffmpegEx)
                {
                    _logger.Error(ffmpegEx, "FFMpeg transcoding failed. Logic will attempt to process original file, but it may fail if format is incorrect.");
                    // Fallback: try to use the input file directly if it happened to be WAV
                    if (File.Exists(tempOutputFile)) File.Delete(tempOutputFile);
                    File.Copy(tempInputFile, tempOutputFile);
                }

                // Read the transcoded file
                using (var processedStream = File.OpenRead(tempOutputFile))
                {
                    _logger.Debug($"Processed audio length: {processedStream.Length} bytes");
                    
                    try
                    {
                        // Create the Vosk model
                        using (Model model = new Model(modelPath))
                        {
                            // Create a new recognizer - Vosk expects 16kHz sample rate
                            using (VoskRecognizer recognizer = new VoskRecognizer(model, 16000.0f))
                            {
                                // Configure the recognizer with more detailed settings
                                recognizer.SetMaxAlternatives(0);
                                recognizer.SetWords(true);

                                byte[] buffer = new byte[4096];
                                int bytesRead;

                                string partialResult = string.Empty;

                                // Process the audio stream in chunks
                                while ((bytesRead = await processedStream.ReadAsync(buffer, 0, buffer.Length)) > 0)
                                {
                                    if (recognizer.AcceptWaveform(buffer, bytesRead))
                                    {
                                        // Get intermediate results
                                        var resultJson = recognizer.Result();
                                        // _logger.Debug($"Intermediate recognition result: {resultJson}"); // Reduced verbosity

                                        var resultObj = JsonSerializer.Deserialize<VoskResult>(resultJson);
                                        if (!string.IsNullOrEmpty(resultObj?.Text))
                                        {
                                            partialResult += resultObj.Text + " ";
                                        }
                                    }
                                }

                                // Get the final result
                                var finalResultJson = recognizer.FinalResult();
                                _logger.Info($"Final recognition result: {finalResultJson}");

                                var finalResult = JsonSerializer.Deserialize<VoskResult>(finalResultJson);

                                // Combine all results
                                string fullText = (partialResult + " " + (finalResult?.Text ?? "")).Trim();

                                _logger.Info($"Transcription complete. Result length: {fullText.Length} characters");

                                return SpeechTranscriptionResult.Succeeded(fullText);
                            }
                        }
                    }
                    catch (Exception modelEx)
                    {
                        _logger.Error(modelEx, $"Error during speech recognition: {modelEx.Message}");
                        return SpeechTranscriptionResult.Failed(SpeechTranscriptionResult.UnexpectedErrorMessage);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex, $"Error in ConvertSpeechToTextAsync: {ex.Message}");

                // The exception text stays in the log: it can name server paths or the FFmpeg setup
                if (ex.Message.Contains("model"))
                {
                    return SpeechTranscriptionResult.Failed("Speech recognition model is missing or invalid. Please try again later.");
                }

                return SpeechTranscriptionResult.Failed(SpeechTranscriptionResult.UnexpectedErrorMessage);
            }
            finally
            {
                // Cleanup temp files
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

        private async Task<bool> EnsureModelExistsAsync(string language)
        {
            // Get model URL for the specified language, or use small model as fallback
            if (!_modelUrls.TryGetValue(language, out var modelUrl))
            {
                _logger.Warn($"No model URL found for language '{language}'. Using small English model as fallback.");
                language = "small";
                modelUrl = _modelUrls["small"];
            }

            string modelPath = Path.Combine(_modelsBasePath, language);

            // Use a lock to prevent multiple simultaneous downloads
            lock (_modelDownloadLock)
            {
                if (_isDownloadingModel)
                {
                    _logger.Info("Model download already in progress, waiting...");
                    // Return true to indicate we should wait for the download
                    return true;
                }

                _isDownloadingModel = true;
            }

            try
            {
                // Check again if model exists (might have been downloaded by another request)
                if (Directory.Exists(modelPath) && Directory.GetFiles(modelPath, "*", SearchOption.AllDirectories).Any())
                {
                    _logger.Info($"Model for language '{language}' already exists, skipping download");
                    _isDownloadingModel = false;
                    return true;
                }

                // Create model directory
                if (!Directory.Exists(modelPath))
                {
                    Directory.CreateDirectory(modelPath);
                }

                // Download the model
                using (var httpClient = _httpClientFactory.CreateClient("VoskDownload"))
                {
                    // Set a timeout for the download (large models may take longer)
                    httpClient.Timeout = TimeSpan.FromMinutes(20);

                    // Create a temporary file to save the zip
                    string zipPath = Path.Combine(_modelsBasePath, $"{language}.zip");

                    _logger.Info($"Downloading model for language '{language}' from {modelUrl}");

                    // Start the download
                    var response = await httpClient.GetAsync(modelUrl, HttpCompletionOption.ResponseHeadersRead);
                    response.EnsureSuccessStatusCode();

                    // Get the total file size for progress reporting
                    var totalBytes = response.Content.Headers.ContentLength ?? -1L;

                    // Open a file stream to save the downloaded content
                    using (var fileStream = new FileStream(zipPath, FileMode.Create, FileAccess.Write, FileShare.None))
                    using (var downloadStream = await response.Content.ReadAsStreamAsync())
                    {
                        // Download the file in chunks
                        var buffer = new byte[8192];
                        var bytesRead = 0;
                        var totalBytesRead = 0L;

                        while ((bytesRead = await downloadStream.ReadAsync(buffer, 0, buffer.Length)) > 0)
                        {
                            await fileStream.WriteAsync(buffer, 0, bytesRead);
                            totalBytesRead += bytesRead;

                            // Log progress for large files
                            if (totalBytes > 0 && totalBytesRead % (totalBytes / 10) < 8192)
                            {
                                _logger.Info($"Download progress: {(int)(totalBytesRead * 100 / totalBytes)}%");
                            }
                        }
                    }

                    _logger.Info($"Model download complete for language '{language}', extracting...");

                    // Extract the zip file
                    var tempExtractPath = Path.Combine(_modelsBasePath, $"temp_{language}");
                    if (Directory.Exists(tempExtractPath))
                    {
                        Directory.Delete(tempExtractPath, true);
                    }

                    Directory.CreateDirectory(tempExtractPath);
                    ZipFile.ExtractToDirectory(zipPath, tempExtractPath);

                    // Find the extracted model directory - it's usually the only directory in the extracted folder
                    var extractedModelDir = Directory.GetDirectories(tempExtractPath).FirstOrDefault();
                    if (extractedModelDir == null)
                    {
                        _logger.Error($"Failed to extract model directory for language '{language}'");
                        return false;
                    }

                    // Remove the existing model directory if it exists
                    if (Directory.Exists(modelPath))
                    {
                        Directory.Delete(modelPath, true);
                    }

                    // Move the extracted content to the final language-specific directory
                    Directory.Move(extractedModelDir, modelPath);

                    // Clean up temporary files
                    if (Directory.Exists(tempExtractPath))
                    {
                        Directory.Delete(tempExtractPath, true);
                    }

                    if (File.Exists(zipPath))
                    {
                        File.Delete(zipPath);
                    }

                    _logger.Info($"Model extracted for language '{language}' to {modelPath}");
                    return true;
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex, $"Error downloading model for language '{language}': {ex.Message}");
                return false;
            }
            finally
            {
                _isDownloadingModel = false;
            }
        }

        // Helper class to deserialize Vosk JSON response
        private class VoskResult
        {
            public string Text { get; set; } = string.Empty;
            public List<WordInfo> Result { get; set; } = new List<WordInfo>();

            public class WordInfo
            {
                public double Conf { get; set; }
                public double End { get; set; }
                public double Start { get; set; }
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
