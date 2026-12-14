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
        /// <summary>Sent when the client gave none: what browsers record by default.</summary>
        public const string Fallback = "audio/webm";

        /// <summary>
        /// Formats Gemini documents for audio input on both the Gemini API and Vertex AI; anything else
        /// (WebM from Chrome/Android, MP4/M4A from Safari/iOS) is converted to FLAC first when FFmpeg is available.
        /// </summary>
        public static readonly IReadOnlySet<string> GeminiNative = new HashSet<string>(StringComparer.Ordinal)
        {
            "audio/wav", "audio/mp3", "audio/aiff", "audio/aac", "audio/ogg", "audio/flac",
        };

        private static readonly Dictionary<string, string> Aliases = new(StringComparer.Ordinal)
        {
            ["video/webm"] = "audio/webm",
            ["video/mp4"] = "audio/mp4",
            ["audio/x-m4a"] = "audio/mp4",
            ["audio/m4a"] = "audio/mp4",
            ["audio/mpeg"] = "audio/mp3",
            ["audio/x-wav"] = "audio/wav",
            ["audio/wave"] = "audio/wav",
            ["audio/vnd.wave"] = "audio/wav",
            ["audio/x-aiff"] = "audio/aiff",
            ["audio/x-aac"] = "audio/aac",
            ["audio/x-flac"] = "audio/flac",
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
