using FluentAssertions;
using Sentry;
using VoxSpend.WebApi.Monitoring;

namespace VoxSpend.Tests.Unit.Monitoring;

[TestFixture]
public class SentryEventScrubberTests
{
    private static SentryEvent CreateEventWithSensitiveData()
    {
        var sentryEvent = new SentryEvent(new InvalidOperationException("boom"));
        sentryEvent.Request.Url = "https://api.example.test/api/auth/google/callback?code=secret-code&state=xyz";
        sentryEvent.Request.QueryString = "code=secret-code&state=xyz";
        sentryEvent.Request.Cookies = "refreshToken=refresh-secret";
        sentryEvent.Request.Data = new { transcript = "I spent 42 dollars on groceries" };
        sentryEvent.Request.Headers["Authorization"] = "Bearer jwt-secret";
        sentryEvent.Request.Headers["Cookie"] = "refreshToken=refresh-secret";
        sentryEvent.Request.Headers["X-Refresh-Token"] = "refresh-secret";
        sentryEvent.Request.Headers["Content-Type"] = "application/json";
        sentryEvent.User = new SentryUser
        {
            Id = "6f9619ff-8b86-d011-b42d-00c04fc964ff",
            Email = "someone@example.test",
            Username = "someone",
            IpAddress = "203.0.113.7"
        };
        sentryEvent.User.Other["name"] = "Someone";
        return sentryEvent;
    }

    [Test]
    public void ScrubEvent_RemovesRequestBodyCookiesAndQueryString()
    {
        var scrubbed = SentryEventScrubber.ScrubEvent(CreateEventWithSensitiveData());

        scrubbed.Request.Data.Should().BeNull();
        scrubbed.Request.Cookies.Should().BeNull();
        scrubbed.Request.QueryString.Should().BeNull();
        scrubbed.Request.Url.Should().Be("https://api.example.test/api/auth/google/callback?[Filtered]");
    }

    [Test]
    public void ScrubEvent_RemovesAuthAndTokenHeaders_KeepsHarmlessOnes()
    {
        var scrubbed = SentryEventScrubber.ScrubEvent(CreateEventWithSensitiveData());

        scrubbed.Request.Headers.Should().NotContainKeys("Authorization", "Cookie", "X-Refresh-Token");
        scrubbed.Request.Headers.Should().ContainKey("Content-Type");
    }

    [Test]
    public void ScrubEvent_KeepsOnlyUserId()
    {
        var scrubbed = SentryEventScrubber.ScrubEvent(CreateEventWithSensitiveData());

        scrubbed.User.Id.Should().Be("6f9619ff-8b86-d011-b42d-00c04fc964ff");
        scrubbed.User.Email.Should().BeNull();
        scrubbed.User.Username.Should().BeNull();
        scrubbed.User.IpAddress.Should().BeNull();
        scrubbed.User.Other.Should().BeEmpty();
    }

    [Test]
    public void ScrubBreadcrumb_StripsQueryStringsFromMessageAndData()
    {
        var breadcrumb = new Breadcrumb(
            "Request starting HTTP/1.1 GET https://api.example.test/latest?access_key=key-secret - -",
            "http",
            new Dictionary<string, string> { ["url"] = "https://api.example.test/latest?access_key=key-secret" },
            "http",
            BreadcrumbLevel.Info);

        var scrubbed = SentryEventScrubber.ScrubBreadcrumb(breadcrumb);

        scrubbed.Message.Should().Be("Request starting HTTP/1.1 GET https://api.example.test/latest?[Filtered] - -");
        scrubbed.Data!["url"].Should().Be("https://api.example.test/latest?[Filtered]");
        scrubbed.Category.Should().Be("http");
        scrubbed.Level.Should().Be(BreadcrumbLevel.Info);
    }

    [TestCase(null, null)]
    [TestCase("", "")]
    [TestCase("Is the total right? Yes", "Is the total right? Yes")]
    [TestCase("/api/users/me", "/api/users/me")]
    public void StripQueryStrings_LeavesTextWithoutQueryStringsUntouched(string? input, string? expected)
    {
        SentryEventScrubber.StripQueryStrings(input).Should().Be(expected);
    }
}
