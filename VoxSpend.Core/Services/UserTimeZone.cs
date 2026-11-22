using NLog;

namespace VoxSpend.Core.Services
{
    /// <summary>Resolves the IANA time zone the client sends (e.g. "Asia/Kuala_Lumpur").</summary>
    public static class UserTimeZone
    {
        // Older app builds don't send a time zone. They were built for UTC+8 users, so keep that as the fallback.
        public static readonly TimeZoneInfo Fallback =
            TimeZoneInfo.CreateCustomTimeZone("UTC+08", TimeSpan.FromHours(8), "UTC+08", "UTC+08");

        private static readonly Logger Log = LogManager.GetCurrentClassLogger();

        public static TimeZoneInfo Find(string? timeZoneId)
        {
            if (string.IsNullOrWhiteSpace(timeZoneId))
                return Fallback;

            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
            }
            catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
            {
                Log.Warn(ex, "Unknown time zone from client, using UTC+8");
                return Fallback;
            }
        }
    }
}
