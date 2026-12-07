using FluentAssertions;
using VoxSpend.Core.Services;

namespace VoxSpend.Tests.Unit.Services;

[TestFixture]
public class UserTimeZoneTests
{
    [TestCase("America/New_York")]
    [TestCase("Asia/Tokyo")]
    public void Find_ValidIanaId_ReturnsExpectedTimeZone(string timeZoneId)
    {
        var expected = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);

        var result = UserTimeZone.Find(timeZoneId);

        result.Should().Be(expected);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public void Find_NullOrWhitespace_FallsBackToUtcPlus8(string? timeZoneId)
    {
        var result = UserTimeZone.Find(timeZoneId);

        result.Should().Be(UserTimeZone.Fallback);
        result.BaseUtcOffset.Should().Be(TimeSpan.FromHours(8));
    }

    [TestCase("Not/A_Real_Zone")]
    [TestCase("InvalidTimeZoneId")]
    public void Find_UnknownTimeZoneId_FallsBackToUtcPlus8(string timeZoneId)
    {
        var result = UserTimeZone.Find(timeZoneId);

        result.Should().Be(UserTimeZone.Fallback);
        result.BaseUtcOffset.Should().Be(TimeSpan.FromHours(8));
    }

    [TestCase("America/New_York")]
    [TestCase("Asia/Tokyo")]
    public void FindOrUtc_ValidIanaId_ReturnsExpectedTimeZone(string timeZoneId)
    {
        var expected = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);

        var result = UserTimeZone.FindOrUtc(timeZoneId);

        result.Should().Be(expected);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public void FindOrUtc_NullOrWhitespace_FallsBackToUtc(string? timeZoneId)
    {
        var result = UserTimeZone.FindOrUtc(timeZoneId);

        result.Should().Be(TimeZoneInfo.Utc);
    }

    [TestCase("Not/A_Real_Zone")]
    [TestCase("InvalidTimeZoneId")]
    public void FindOrUtc_UnknownTimeZoneId_FallsBackToUtc(string timeZoneId)
    {
        var result = UserTimeZone.FindOrUtc(timeZoneId);

        result.Should().Be(TimeZoneInfo.Utc);
    }
}
