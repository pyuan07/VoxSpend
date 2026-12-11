using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NLog;
using VoxSpend.Core.Interfaces.Voices;

namespace VoxSpend.Core.Services.Voices
{
    public class VoiceServiceProvider : IVoiceServiceProvider
    {
        private readonly ILogger _logger;
        private readonly Dictionary<string, Func<IVoiceService>> _factories;
        private readonly string _currentServiceName;

        public IVoiceService CurrentService => _factories.TryGetValue(_currentServiceName, out var factory)
            ? factory()
            : throw new InvalidOperationException($"Voice service '{_currentServiceName}' is not available");

        public string CurrentServiceName => _currentServiceName;

        /// <summary>DI constructor: resolves voice providers lazily and exposes only configured/enabled providers.</summary>
        public VoiceServiceProvider(IConfiguration configuration, IServiceProvider serviceProvider)
        {
            ArgumentNullException.ThrowIfNull(configuration);
            ArgumentNullException.ThrowIfNull(serviceProvider);

            _logger = LogManager.GetLogger(GetType().FullName);
            _factories = new Dictionary<string, Func<IVoiceService>>(StringComparer.OrdinalIgnoreCase);

            var configuredDefault = (configuration["VoiceSettings:DefaultProvider"] ?? "vosk").Trim();
            var enableVosk = configuration.GetValue("VoiceSettings:EnableVosk", false)
                || string.Equals(configuredDefault, "vosk", StringComparison.OrdinalIgnoreCase);

            if (enableVosk)
            {
                _factories["vosk"] = () => serviceProvider.GetRequiredService<VoskVoiceService>();
            }

            if (HasRealValue(configuration["DeepgramSettings:ApiKey"])
                || string.Equals(configuredDefault, "deepgram", StringComparison.OrdinalIgnoreCase))
            {
                _factories["deepgram"] = () => serviceProvider.GetRequiredService<DeepgramVoiceService>();
            }

            if ((HasRealValue(configuration["AzureSpeechSettings:SubscriptionKey"])
                 && HasRealValue(configuration["AzureSpeechSettings:Region"]))
                || string.Equals(configuredDefault, "azure", StringComparison.OrdinalIgnoreCase))
            {
                _factories["azure"] = () => serviceProvider.GetRequiredService<AzureSpeechVoiceService>();
            }

            _currentServiceName = _factories.ContainsKey(configuredDefault)
                ? configuredDefault
                : _factories.Keys.FirstOrDefault() ?? "vosk";

            if (!_factories.ContainsKey(configuredDefault) && _factories.ContainsKey(_currentServiceName))
            {
                _logger.Warn("Default voice service '{Requested}' is not available. Using '{Fallback}' instead.",
                    configuredDefault, _currentServiceName);
            }

            _logger.Info("Voice service provider initialized with default service: {Provider}", _currentServiceName);
        }

        /// <summary>Unit-test constructor accepting pre-built service instances.</summary>
        public VoiceServiceProvider(
            IConfiguration configuration,
            VoskVoiceService voskService,
            DeepgramVoiceService deepgramService,
            AzureSpeechVoiceService azureService)
        {
            _logger = LogManager.GetLogger(GetType().FullName);

            _factories = new Dictionary<string, Func<IVoiceService>>(StringComparer.OrdinalIgnoreCase)
            {
                { "vosk", () => voskService },
                { "deepgram", () => deepgramService },
                { "azure", () => azureService }
            };

            _currentServiceName = configuration["VoiceSettings:DefaultProvider"] ?? "vosk";

            if (!_factories.ContainsKey(_currentServiceName))
            {
                _logger.Warn("Default voice service '{Requested}' is not available. Using 'vosk' instead.", _currentServiceName);
                _currentServiceName = "vosk";
            }

            _logger.Info("Voice service provider initialized with default service: {Provider}", _currentServiceName);
        }

        public string[] GetAvailableServices() => _factories.Keys.ToArray();

        public IVoiceService GetService(string? serviceName = null)
        {
            if (string.IsNullOrWhiteSpace(serviceName))
            {
                return CurrentService;
            }

            if (_factories.TryGetValue(serviceName.Trim(), out var factory))
            {
                return factory();
            }

            throw new ArgumentException($"Unsupported voice service provider '{serviceName}'. Available: {string.Join(", ", _factories.Keys)}.", nameof(serviceName));
        }

        private static bool HasRealValue(string? value) =>
            !string.IsNullOrWhiteSpace(value)
            && !value.TrimStart().StartsWith("PLACEHOLDER", StringComparison.OrdinalIgnoreCase)
            && !value.Contains("${", StringComparison.Ordinal);
    }
}