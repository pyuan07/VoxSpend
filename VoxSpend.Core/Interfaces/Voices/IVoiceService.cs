using System;
using System.IO;
using System.Threading.Tasks;

namespace VoxSpend.Core.Interfaces.Voices
{
    public interface IVoiceService
    {
        /// <summary>
        /// Converts audio file to text
        /// </summary>
        /// <param name="audioStream">The audio file stream</param>
        /// <param name="language">The language code (e.g., "en", "cn"); uses default if not specified</param>
        /// <returns>Transcribed text from the audio</returns>
        Task<SpeechTranscriptionResult> ConvertSpeechToTextAsync(Stream audioStream, string? language = null);
    }
}
