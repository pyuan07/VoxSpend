using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using NLog;
using VoxSpend.Core.Interfaces.Voices;

namespace VoxSpend.Core.Services.Voices
{
    public class VoiceServiceProvider : IVoiceServiceProvider
    {
        private readonly ILogger _logger;
        private readonly Dictionary<string, IVoiceService> _services;
        private string _currentServiceName;

        public IVoiceService CurrentService => _services.ContainsKey(_currentServiceName)
            ? _services[_currentServiceName]
            : throw new InvalidOperationException($"Voice service '{_currentServiceName}' is not available");

        public string CurrentServiceName => _currentServiceName;

        public VoiceServiceProvider(
            IConfiguration configuration,
            VoskVoiceService voskService,
            DeepgramVoiceService deepgramService,
            AzureSpeechVoiceService azureService)
        {
            _logger = LogManager.GetLogger(GetType().FullName);

            // Register available services
            _services = new Dictionary<string, IVoiceService>(StringComparer.OrdinalIgnoreCase)
            {
                { "vosk", voskService },
                { "deepgram", deepgramService },
                { "azure", azureService }
            };

            // Get default service from configuration or use Vosk
            _currentServiceName = configuration["VoiceSettings:DefaultProvider"] ?? "vosk";

            // Validate the default service
            if (!_services.ContainsKey(_currentServiceName))
            {
                _logger.Warn($"Default voice service '{_currentServiceName}' is not available. Using 'vosk' instead.");
                _currentServiceName = "vosk";
            }

            _logger.Info($"Voice service provider initialized with default service: {_currentServiceName}");
        }

        public string[] GetAvailableServices()
        {
            return _services.Keys.ToArray();
        }

        public IVoiceService GetService(string? serviceName = null)
        {
            if (string.IsNullOrWhiteSpace(serviceName))
            {
                return CurrentService;
            }

            if (_services.TryGetValue(serviceName.Trim(), out var service))
            {
                return service;
            }

            throw new ArgumentException($"Unsupported voice service provider '{serviceName}'. Available: {string.Join(", ", _services.Keys)}.", nameof(serviceName));
        }

        public async Task<SpeechTranscriptionResult> ConvertSpeechToTextAsync(Stream audioStream, string language = null)
        {
            if (audioStream == null || audioStream.Length == 0)
            {
                _logger.Warn("Empty or null audio stream provided");
                return SpeechTranscriptionResult.Failed("No audio data provided.");
            }

            _logger.Info($"Converting speech to text using {_currentServiceName} service");

            try
            {
                return await CurrentService.ConvertSpeechToTextAsync(audioStream, language);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, $"Error using {_currentServiceName} service: {ex.Message}");
                return SpeechTranscriptionResult.Failed($"Error during speech recognition: {ex.Message}");
            }
        }
    }
}