namespace VoxSpend.Core.Interfaces.Voices
{
    public enum SpeechTranscriptionStatus
    {
        Success,
        NoSpeech,
        Error
    }

    public sealed record SpeechTranscriptionResult(
        SpeechTranscriptionStatus Status,
        string? Transcript = null,
        string? ErrorMessage = null)
    {
        public bool IsSuccess => Status == SpeechTranscriptionStatus.Success && !string.IsNullOrWhiteSpace(Transcript);

        public static SpeechTranscriptionResult Succeeded(string? transcript) =>
            string.IsNullOrWhiteSpace(transcript)
                ? NoSpeechDetected()
                : new(SpeechTranscriptionStatus.Success, Transcript: transcript);

        /// <summary>The client matches "No speech detected" to show its own localized message.</summary>
        public const string NoSpeechMessage = "No speech detected in the audio.";

        public static SpeechTranscriptionResult NoSpeechDetected() =>
            new(SpeechTranscriptionStatus.NoSpeech, ErrorMessage: NoSpeechMessage);

        /// <summary>Shown to the user when transcription throws; the exception itself is only logged.</summary>
        public const string UnexpectedErrorMessage = "Speech recognition failed. Please try again.";

        public static SpeechTranscriptionResult Failed(string errorMessage) =>
            new(SpeechTranscriptionStatus.Error, ErrorMessage: errorMessage);
    }
}
