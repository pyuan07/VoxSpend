using FluentAssertions;
using VoxSpend.Core.Services.RecurringTransactions;
using VoxSpend.Data.Enums;

namespace VoxSpend.Tests.Unit.Services.RecurringTransactions;

[TestFixture]
public class RecurrenceScheduleTests
{
    private static readonly TimeZoneInfo KualaLumpur = TimeZoneInfo.FindSystemTimeZoneById("Asia/Kuala_Lumpur");
    private static readonly TimeZoneInfo NewYork = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");

    private static DateTimeOffset LocalMidnight(int year, int month, int day, TimeZoneInfo zone)
        => RecurrenceSchedule.StartOfLocalDay(new DateOnly(year, month, day), zone);

    private static RecurrenceSchedule Schedule(
        DateOnly start, RecurrencePattern pattern, TimeZoneInfo zone, int interval = 1, DateOnly? end = null)
        => new(
            RecurrenceSchedule.StartOfLocalDay(start, zone),
            end.HasValue ? RecurrenceSchedule.StartOfLocalDay(end.Value, zone) : null,
            pattern,
            interval,
            zone);

    [Test]
    public void Monthly_OnThe31st_ClampsToMonthEnd_WithoutDrifting()
    {
        var schedule = Schedule(new DateOnly(2026, 1, 31), RecurrencePattern.Monthly, KualaLumpur);

        Enumerable.Range(0, 5).Select(schedule.LocalDateOf).Should().Equal(
            new DateOnly(2026, 1, 31),
            new DateOnly(2026, 2, 28),
            new DateOnly(2026, 3, 31),
            new DateOnly(2026, 4, 30),
            new DateOnly(2026, 5, 31));
    }

    [Test]
    public void Monthly_OnThe31st_UsesFeb29InALeapYear()
    {
        var schedule = Schedule(new DateOnly(2028, 1, 31), RecurrencePattern.Monthly, KualaLumpur);

        schedule.LocalDateOf(1).Should().Be(new DateOnly(2028, 2, 29));
    }

    [Test]
    public void Quarterly_FromNovember30_ClampsFebruaryThenReturnsTo30th()
    {
        var schedule = Schedule(new DateOnly(2025, 11, 30), RecurrencePattern.Quarterly, KualaLumpur);

        schedule.LocalDateOf(1).Should().Be(new DateOnly(2026, 2, 28));
        schedule.LocalDateOf(2).Should().Be(new DateOnly(2026, 5, 30));
    }

    [Test]
    public void Annually_FromFeb29_FallsOnFeb28InCommonYears()
    {
        var schedule = Schedule(new DateOnly(2028, 2, 29), RecurrencePattern.Annually, KualaLumpur);

        schedule.LocalDateOf(1).Should().Be(new DateOnly(2029, 2, 28));
        schedule.LocalDateOf(4).Should().Be(new DateOnly(2032, 2, 29));
    }

    [TestCase(RecurrencePattern.Daily, 3, "2026-01-04")]
    [TestCase(RecurrencePattern.Weekly, 2, "2026-01-15")]
    [TestCase(RecurrencePattern.Monthly, 2, "2026-03-01")]
    public void Interval_MultipliesThePeriod(RecurrencePattern pattern, int interval, string expectedSecond)
    {
        var schedule = Schedule(new DateOnly(2026, 1, 1), pattern, KualaLumpur, interval);

        schedule.LocalDateOf(1).Should().Be(DateOnly.Parse(expectedSecond, System.Globalization.CultureInfo.InvariantCulture));
    }

    [Test]
    public void Occurrence_IsLocalMidnightInTheRuleTimeZone()
    {
        var schedule = Schedule(new DateOnly(2026, 1, 31), RecurrencePattern.Monthly, KualaLumpur);

        // Midnight in Kuala Lumpur (UTC+8) is 16:00 UTC the day before.
        schedule.OccurrenceAt(0).Should().Be(new DateTimeOffset(2026, 1, 30, 16, 0, 0, TimeSpan.Zero));
        schedule.OccurrenceAt(0)!.Value.Offset.Should().Be(TimeSpan.Zero);
    }

    [Test]
    public void Occurrence_FollowsDaylightSavingChanges()
    {
        // New York moves from UTC-5 to UTC-4 on 8 March 2026.
        var schedule = Schedule(new DateOnly(2026, 3, 7), RecurrencePattern.Daily, NewYork);

        schedule.OccurrenceAt(0).Should().Be(new DateTimeOffset(2026, 3, 7, 5, 0, 0, TimeSpan.Zero));
        schedule.OccurrenceAt(2).Should().Be(new DateTimeOffset(2026, 3, 9, 4, 0, 0, TimeSpan.Zero));
    }

    [Test]
    public void SameRule_InDifferentTimeZones_RunsAtDifferentInstants()
    {
        var day = new DateOnly(2026, 6, 15);

        var kl = Schedule(day, RecurrencePattern.Monthly, KualaLumpur).OccurrenceAt(0);
        var ny = Schedule(day, RecurrencePattern.Monthly, NewYork).OccurrenceAt(0);

        (ny!.Value - kl!.Value).Should().Be(TimeSpan.FromHours(12));
    }

    [Test]
    public void NextAfter_AClampedOccurrence_ReturnsToTheAnchorDay()
    {
        var schedule = Schedule(new DateOnly(2026, 1, 31), RecurrencePattern.Monthly, KualaLumpur);

        var next = schedule.NextAfter(LocalMidnight(2026, 2, 28, KualaLumpur));

        next.Should().Be(LocalMidnight(2026, 3, 31, KualaLumpur));
    }

    [Test]
    public void FirstOnOrAfter_IncludesAnOccurrenceExactlyAtTheBound()
    {
        var schedule = Schedule(new DateOnly(2026, 1, 31), RecurrencePattern.Monthly, KualaLumpur);
        var feb28 = LocalMidnight(2026, 2, 28, KualaLumpur);

        schedule.FirstOnOrAfter(feb28).Should().Be(feb28);
        schedule.NextAfter(feb28).Should().Be(LocalMidnight(2026, 3, 31, KualaLumpur));
    }

    [Test]
    public void FirstOnOrAfter_FarFromTheStart_FindsTheRightOccurrence()
    {
        var schedule = Schedule(new DateOnly(2020, 1, 31), RecurrencePattern.Monthly, KualaLumpur);

        var result = schedule.FirstOnOrAfter(LocalMidnight(2026, 4, 1, KualaLumpur));

        result.Should().Be(LocalMidnight(2026, 4, 30, KualaLumpur));
    }

    [Test]
    public void EndDate_IsInclusive_AndStopsTheSchedule()
    {
        var schedule = Schedule(new DateOnly(2026, 1, 31), RecurrencePattern.Monthly, KualaLumpur,
            end: new DateOnly(2026, 3, 31));

        schedule.OccurrenceAt(2).Should().Be(LocalMidnight(2026, 3, 31, KualaLumpur));
        schedule.OccurrenceAt(3).Should().BeNull();
        schedule.NextAfter(LocalMidnight(2026, 3, 31, KualaLumpur)).Should().BeNull();
    }

    [Test]
    public void ToLocalDate_UsesTheTimeZoneCalendarDay()
    {
        // 20:00 UTC on 31 Jan is already 1 Feb in Kuala Lumpur.
        var instant = new DateTimeOffset(2026, 1, 31, 20, 0, 0, TimeSpan.Zero);

        RecurrenceSchedule.ToLocalDate(instant, KualaLumpur).Should().Be(new DateOnly(2026, 2, 1));
        RecurrenceSchedule.ToLocalDate(instant, NewYork).Should().Be(new DateOnly(2026, 1, 31));
    }

    [Test]
    public void TryFindTimeZone_ReturnsNullForUnknownIds()
    {
        RecurrenceSchedule.TryFindTimeZone("Asia/Kuala_Lumpur").Should().NotBeNull();
        RecurrenceSchedule.TryFindTimeZone("Not/AZone").Should().BeNull();
        RecurrenceSchedule.TryFindTimeZone(null).Should().BeNull();
    }
}
