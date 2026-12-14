namespace VoxSpend.Core.Services.AudioPipeline
{
    /// <summary>
    /// One recording, held in memory (uploads are capped at 10 MB) so a failed direct-audio call can be retried
    /// through the legacy pipeline. <see cref="MimeType"/> is the client's Content-Type, normalised.
    /// <see cref="Language"/> is the app language code (<c>en</c> / <c>cn</c> / <c>tw</c>) or null for auto.
    /// </summary>
    public sealed record AudioInput(byte[] Data, string MimeType, string? Language)
    {
        public int SizeBytes => Data.Length;

        public MemoryStream OpenStream() => new(Data, writable: false);

        public static async Task<AudioInput> ReadAsync(Stream audio, string? mimeType, string? language, CancellationToken cancellationToken = default)
        {
            if (audio.CanSeek)
                audio.Position = 0;
            using var buffer = new MemoryStream();
            await audio.CopyToAsync(buffer, cancellationToken);
            return new AudioInput(buffer.ToArray(), AudioMimeTypes.Normalize(mimeType), language);
        }
    }

    public static class AudioMimeTypes
    {
        public const string Wav = "audio/wav";
        public const string Mp3 = "audio/mp3";
        public const string Mp4 = "audio/mp4";
        public const string Webm = "audio/webm";
        public const string Flac = "audio/flac";

        /// <summary>Sent when the client gave none: what browsers record by default.</summary>
        public const string Fallback = Webm;

        /// <summary>
        /// Formats Gemini documents for audio input on both the Gemini API and Vertex AI; anything else
        /// (WebM from Chrome/Android, MP4/M4A from Safari/iOS) is converted to FLAC first when FFmpeg is available.
        /// </summary>
        public static readonly IReadOnlySet<string> GeminiNative = new HashSet<string>(StringComparer.Ordinal)
        {
            Wav, Mp3, "audio/aiff", "audio/aac", "audio/ogg", Flac,
        };

        private static readonly Dictionary<string, string> Aliases = new(StringComparer.Ordinal)
        {
            ["video/webm"] = Webm,
            ["video/mp4"] = Mp4,
            ["audio/x-m4a"] = Mp4,
            ["audio/m4a"] = Mp4,
            ["audio/mpeg"] = Mp3,
            ["audio/x-wav"] = Wav,
            ["audio/wave"] = Wav,
            ["audio/vnd.wave"] = Wav,
            ["audio/x-aiff"] = "audio/aiff",
            ["audio/x-aac"] = "audio/aac",
            ["audio/x-flac"] = Flac,
            ["audio/opus"] = "audio/ogg",
        };

        /// <summary>"audio/webm; codecs=opus" → "audio/webm"; known aliases to one name; empty → <see cref="Fallback"/>.</summary>
        public static string Normalize(string? mimeType)
        {
            var type = (mimeType ?? string.Empty).Split(';')[0].Trim().ToLowerInvariant();
            if (type.Length == 0 || type == "application/octet-stream")
                return Fallback;
            return Aliases.TryGetValue(type, out var alias) ? alias : type;
        }

        public static bool IsGeminiNative(string mimeType) => GeminiNative.Contains(mimeType);
    }
}
