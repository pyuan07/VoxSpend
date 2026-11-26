using System.Threading.Tasks;
using System.IO;

namespace VoxSpend.Core.Interfaces.Voices
{
    public interface IVoiceServiceProvider
    {
        /// <summary>
        /// Gets the currently active voice service
        /// </summary>
        IVoiceService CurrentService { get; }

        /// <summary>
        /// Get the name of the currently active voice service
        /// </summary>
        string CurrentServiceName { get; }

        /// <summary>
        /// Switch to a specific voice service provider
        /// </summary>
        /// <param name="serviceName">The name of the service to switch to (e.g., "vosk", "deepgram")</param>
        /// <returns>True if the switch was successful, false otherwise</returns>
        bool SwitchService(string serviceName);

        /// <summary>
        /// Get the list of available service names
        /// </summary>
        string[] GetAvailableServices();

        /// <summary>
        /// Gets the voice service for the given provider name, or the current default service if omitted
        /// </summary>
        IVoiceService GetService(string? serviceName = null);

        /// <summary>
        /// Convenience method to perform speech-to-text using the current service
        /// </summary>
        /// <param name="audioStream">The audio stream to process</param>
        /// <param name="language">Optional language code</param>
        /// <returns>Typed transcription result</returns>
        Task<SpeechTranscriptionResult> ConvertSpeechToTextAsync(Stream audioStream, string language = null);
    }
}