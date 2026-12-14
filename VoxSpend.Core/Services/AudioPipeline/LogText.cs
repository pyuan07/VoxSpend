namespace VoxSpend.Core.Services.AudioPipeline
{
    /// <summary>
    /// Makes a client-influenced value (an upload's Content-Type, a user's own model name) safe to write to a log:
    /// line breaks are replaced so it can't start a forged log line, and it is capped in length.
    /// </summary>
    internal static class LogText
    {
        private const int MaxLength = 100;

        public static string Safe(string? value)
        {
            if (string.IsNullOrEmpty(value))
                return string.Empty;
            var clean = value.Replace('\n', '_').Replace('\r', '_');
            return clean.Length > MaxLength ? clean[..MaxLength] : clean;
        }
    }
}
