using VoxSpend.Data.Enums;

namespace VoxSpend.Core.Services.RecurringTransactions;

/// <summary>
/// Works out when a recurring transaction occurs.
/// </summary>
/// <remarks>
/// Occurrences fall on calendar days in the rule's own time zone, at local midnight.
/// Occurrence <c>n</c> is always computed from the start date (never from the previous
/// occurrence), so a rule that starts on the 31st runs on Jan 31, Feb 28/29, Mar 31 and
/// does not drift to the 28th. All returned instants are UTC.
/// </remarks>
public sealed class RecurrenceSchedule
{
    private readonly DateOnly _anchor;
    private readonly RecurrencePattern _pattern;
    private readonly int _interval;
    private readonly DateOnly? _lastDay;

    public TimeZoneInfo TimeZone { get; }

    public RecurrenceSchedule(
        DateTimeOffset startDate,
        DateTimeOffset? endDate,
        RecurrencePattern pattern,
        int interval,
        TimeZoneInfo timeZone)
    {
        ArgumentNullException.ThrowIfNull(timeZone);
        if (interval < 1)
            throw new ArgumentOutOfRangeException(nameof(interval), "Interval must be at least 1.");

        TimeZone = timeZone;
        _pattern = pattern;
        _interval = interval;
        _anchor = ToLocalDate(startDate, timeZone);
        _lastDay = endDate.HasValue ? ToLocalDate(endDate.Value, timeZone) : null;
    }

    /// <summary>
    /// The local calendar day of occurrence <paramref name="index"/> (0 = the start date).
    /// </summary>
    public DateOnly LocalDateOf(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        long steps = (long)index * _interval;
        return _pattern switch
        {
            RecurrencePattern.Daily => _anchor.AddDays(checked((int)steps)),
            RecurrencePattern.Weekly => _anchor.AddDays(checked((int)(steps * 7))),
            RecurrencePattern.Monthly => _anchor.AddMonths(checked((int)steps)),
            RecurrencePattern.Quarterly => _anchor.AddMonths(checked((int)(steps * 3))),
            RecurrencePattern.Annually => _anchor.AddYears(checked((int)steps)),
            _ => throw new ArgumentOutOfRangeException(nameof(_pattern), _pattern, "Unknown recurrence pattern.")
        };
    }

    /// <summary>
    /// The UTC instant of occurrence <paramref name="index"/>, or null once past the end date.
    /// </summary>
    public DateTimeOffset? OccurrenceAt(int index)
    {
        var day = LocalDateOf(index);
        if (_lastDay.HasValue && day > _lastDay.Value)
            return null;
        return StartOfLocalDay(day, TimeZone);
    }

    /// <summary>
    /// The first occurrence strictly after <paramref name="after"/>, or null if the schedule has ended.
    /// </summary>
    public DateTimeOffset? NextAfter(DateTimeOffset after) => FirstMatching(after, inclusive: false);

    /// <summary>
    /// The first occurrence at or after <paramref name="from"/>, or null if the schedule has ended.
    /// </summary>
    public DateTimeOffset? FirstOnOrAfter(DateTimeOffset from) => FirstMatching(from, inclusive: true);

    private DateTimeOffset? FirstMatching(DateTimeOffset bound, bool inclusive)
    {
        // Jump close to the answer, then step. The estimate is never past the answer
        // because it is based on whole periods between the anchor and the bound.
        var index = Math.Max(0, EstimateIndex(ToLocalDate(bound, TimeZone)) - 1);
        while (true)
        {
            var occurrence = OccurrenceAt(index);
            if (occurrence is null)
                return null;
            if (inclusive ? occurrence.Value >= bound : occurrence.Value > bound)
                return occurrence;
            index++;
        }
    }

    private int EstimateIndex(DateOnly day)
    {
        if (day <= _anchor)
            return 0;

        int months = (day.Year - _anchor.Year) * 12 + day.Month - _anchor.Month;
        int days = day.DayNumber - _anchor.DayNumber;
        return _pattern switch
        {
            RecurrencePattern.Daily => days / _interval,
            RecurrencePattern.Weekly => days / (7 * _interval),
            RecurrencePattern.Monthly => months / _interval,
            RecurrencePattern.Quarterly => months / (3 * _interval),
            RecurrencePattern.Annually => months / (12 * _interval),
            _ => 0
        };
    }

    /// <summary>
    /// The local calendar day of <paramref name="instant"/> in <paramref name="timeZone"/>.
    /// </summary>
    public static DateOnly ToLocalDate(DateTimeOffset instant, TimeZoneInfo timeZone)
        => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, timeZone).DateTime);

    /// <summary>
    /// UTC instant of local midnight on <paramref name="day"/>. If midnight does not exist
    /// that day (a DST jump at midnight), uses the first valid local time after it.
    /// </summary>
    public static DateTimeOffset StartOfLocalDay(DateOnly day, TimeZoneInfo timeZone)
    {
        var local = day.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
        while (timeZone.IsInvalidTime(local))
            local = local.AddMinutes(30);

        var offset = timeZone.GetUtcOffset(local);
        return new DateTimeOffset(local, offset).ToUniversalTime();
    }

    /// <summary>
    /// Resolves an IANA (or Windows) time zone id; returns null when it is unknown.
    /// </summary>
    public static TimeZoneInfo? TryFindTimeZone(string? timeZoneId)
    {
        if (string.IsNullOrWhiteSpace(timeZoneId))
            return null;
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            return null;
        }
    }
}
