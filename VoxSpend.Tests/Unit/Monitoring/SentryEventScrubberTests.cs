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
        sentryEvent.Request.Headers["Referer"] = "https://app.example.test/reset-password?token=reset-secret";
        sentryEvent.Request.Headers["X-Forwarded-For"] = "203.0.113.7";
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

        scrubbed.Request.Headers.Should().NotContainKeys("Authorization", "Cookie", "X-Refresh-Token", "Referer", "X-Forwarded-For");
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

        scrubbed.Should().NotBeNull();
        scrubbed!.Message.Should().Be("Request starting HTTP/1.1 GET https://api.example.test/latest?[Filtered] - -");
        scrubbed.Data!["url"].Should().Be("https://api.example.test/latest?[Filtered]");
        scrubbed.Category.Should().Be("http");
        scrubbed.Level.Should().Be(BreadcrumbLevel.Info);
    }

    [Test]
    public void ScrubEvent_KeepsLogTemplate_DropsFormattedValuesAndPropertyTags()
    {
        var sentryEvent = new SentryEvent
        {
            Message = new SentryMessage
            {
                Message = "Transferred {Amount} {Currency} for {Email:l}",
                Formatted = "Transferred 42.50 USD for someone@example.test"
            }
        };
        sentryEvent.SetTag("Amount", "42.50");
        sentryEvent.SetTag("Currency", "USD");
        sentryEvent.SetTag("Email", "someone@example.test");
        sentryEvent.SetTag("environment-kind", "kept");

        var scrubbed = SentryEventScrubber.ScrubEvent(sentryEvent);

        scrubbed.Message!.Formatted.Should().Be("Transferred {Amount} {Currency} for {Email:l}");
        scrubbed.Tags.Should().NotContainKeys("Amount", "Currency", "Email");
        scrubbed.Tags.Should().ContainKey("environment-kind");
    }

    [Test]
    public void ScrubBreadcrumb_DropsAppLogBreadcrumbs()
    {
        var breadcrumb = new Breadcrumb(
            "Transferred 42.50 USD from account 1 to account 2",
            "default",
            category: "VoxSpend.Core.Services.TransferService");

        SentryEventScrubber.ScrubBreadcrumb(breadcrumb).Should().BeNull();
    }

    [TestCase(null, null)]
    [TestCase("", "")]
    [TestCase("Is the total right? Yes", "Is the total right? Yes")]
    [TestCase("/api/users/me", "/api/users/me")]
    public void StripQueryStrings_LeavesTextWithoutQueryStringsUntouched(string? input, string? expected)
    {
        SentryEventScrubber.StripQueryStrings(input).Should().Be(expected);
    }

    [Test]
    public void ScrubEvent_StripsQueryStringsFromExceptionMessages()
    {
        var sentryEvent = new SentryEvent
        {
            SentryExceptions = new[]
            {
                new Sentry.Protocol.SentryException
                {
                    Type = "HttpRequestException",
                    Value = "Request to https://oauth.example.test/token?code=secret-code&client_secret=xyz failed"
                }
            }
        };

        var scrubbed = SentryEventScrubber.ScrubEvent(sentryEvent);

        scrubbed.SentryExceptions!.Single().Value
            .Should().Be("Request to https://oauth.example.test/token?[Filtered] failed");
    }

    [Test]
    public void ScrubEvent_RemovesCloudflareAndProxyIpHeaders()
    {
        var sentryEvent = new SentryEvent();
        sentryEvent.Request.Headers["CF-Connecting-IP"] = "203.0.113.5";
        sentryEvent.Request.Headers["X-Original-URL"] = "/reset-password?token=secret";
        sentryEvent.Request.Headers["X-Azure-ClientIP"] = "203.0.113.6";
        sentryEvent.Request.Headers["User-Agent"] = "VoxSpendTest";

        var scrubbed = SentryEventScrubber.ScrubEvent(sentryEvent);

        scrubbed.Request.Headers.Should().NotContainKeys("CF-Connecting-IP", "X-Original-URL", "X-Azure-ClientIP");
        scrubbed.Request.Headers.Should().ContainKey("User-Agent");
    }

    [Test]
    public void ScrubTransaction_StripsQueryStringsFromSpanData()
    {
        var seedTx = new SentryTransaction("GET /api/accounts", "http.server");
        using var txMs = new MemoryStream();
        using (var writer = new System.Text.Json.Utf8JsonWriter(txMs))
        {
            seedTx.WriteTo(writer, null);
        }

        var seedSpan = new SentrySpan((SpanId?)null, "http.client")
        {
            Description = "GET https://data.fixer.io/api/latest?access_key=secret-key"
        };
        seedSpan.SetData("url", "https://data.fixer.io/api/latest?access_key=secret-key");
        using var spanMs = new MemoryStream();
        using (var writer = new System.Text.Json.Utf8JsonWriter(spanMs))
        {
            seedSpan.WriteTo(writer, null);
        }

        var txNode = System.Text.Json.Nodes.JsonNode.Parse(txMs.ToArray())!.AsObject();
        txNode["spans"] = new System.Text.Json.Nodes.JsonArray(System.Text.Json.Nodes.JsonNode.Parse(spanMs.ToArray()));
        using var doc = System.Text.Json.JsonDocument.Parse(txNode.ToJsonString());
        var tx = SentryTransaction.FromJson(doc.RootElement);

        var scrubbed = SentryEventScrubber.ScrubTransaction(tx);

        scrubbed.Should().NotBeNull();
        var scrubbedSpan = scrubbed!.Spans.Single();
        scrubbedSpan.Description.Should().Be("GET https://data.fixer.io/api/latest?[Filtered]");
        scrubbedSpan.Data["url"].Should().Be("https://data.fixer.io/api/latest?[Filtered]");
    }
}
