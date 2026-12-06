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

        /// <summary>Resolves an IANA/system time zone ID, falling back to UTC when missing or unknown.</summary>
        public static TimeZoneInfo FindOrUtc(string? timeZoneId)
        {
            if (string.IsNullOrWhiteSpace(timeZoneId))
                return TimeZoneInfo.Utc;

            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
            }
            catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
            {
                return TimeZoneInfo.Utc;
            }
        }

        /// <summary>
        /// UTC instant at which <paramref name="date"/> begins in <paramref name="timeZone"/>.
        /// If local midnight is skipped by a DST change, the standard offset yields the first valid instant of the day.
        /// If it occurs twice, the larger (daylight) offset picks the earlier occurrence, so the first hour of the
        /// day is not counted in the previous day/month.
        /// </summary>
        public static DateTimeOffset StartOfDayUtc(DateOnly date, TimeZoneInfo timeZone)
        {
            var localMidnight = date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
            var offset = timeZone.IsAmbiguousTime(localMidnight)
                ? timeZone.GetAmbiguousTimeOffsets(localMidnight).Max()
                : timeZone.GetUtcOffset(localMidnight);
            return new DateTimeOffset(localMidnight, offset).ToUniversalTime();
        }
    }
}
