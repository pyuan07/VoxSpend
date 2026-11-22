using System.Text.RegularExpressions;
using Sentry;

namespace VoxSpend.WebApi.Monitoring;

/// <summary>
/// Removes personal and secret data from Sentry payloads before they leave the server.
/// Request bodies can hold users' spoken transactions (audio, transcripts, amounts),
/// headers and cookies hold JWTs and refresh tokens, and query strings can hold
/// OAuth codes or third-party API keys, so none of those are ever sent.
/// </summary>
public static class SentryEventScrubber
{
    public const string Filtered = "[Filtered]";

    private static readonly string[] SensitiveHeaderFragments =
    {
        "authorization", "cookie", "token", "api-key", "apikey", "secret"
    };

    // A '?' followed by key=value pairs, e.g. "/callback?code=abc&state=xyz".
    private static readonly Regex QueryStringPattern = new(
        @"\?[^\s""'<>]*=[^\s""'<>]*",
        RegexOptions.Compiled | RegexOptions.CultureInvariant,
        TimeSpan.FromMilliseconds(100));

    public static SentryEvent ScrubEvent(SentryEvent sentryEvent)
    {
        ScrubRequest(sentryEvent.Request);
        ScrubUser(sentryEvent.User);
        return sentryEvent;
    }

    public static SentryTransaction ScrubTransaction(SentryTransaction transaction)
    {
        ScrubRequest(transaction.Request);
        ScrubUser(transaction.User);
        foreach (var span in transaction.Spans)
        {
            span.Description = StripQueryStrings(span.Description);
        }
        return transaction;
    }

    public static Breadcrumb ScrubBreadcrumb(Breadcrumb breadcrumb)
    {
        var data = breadcrumb.Data?.ToDictionary(
            pair => pair.Key,
            pair => StripQueryStrings(pair.Value) ?? string.Empty);

        // BeforeBreadcrumb runs as the breadcrumb is recorded, so the new timestamp is equivalent.
        return new Breadcrumb(
            StripQueryStrings(breadcrumb.Message) ?? string.Empty,
            breadcrumb.Type ?? string.Empty,
            data,
            breadcrumb.Category,
            breadcrumb.Level);
    }

    public static string? StripQueryStrings(string? value) =>
        string.IsNullOrEmpty(value) ? value : QueryStringPattern.Replace(value, "?" + Filtered);

    private static void ScrubRequest(SentryRequest request)
    {
        request.Data = null;
        request.Cookies = null;
        request.QueryString = null;
        request.Url = StripQueryStrings(request.Url);

        var sensitiveHeaders = request.Headers.Keys.Where(IsSensitiveHeader).ToList();
        foreach (var header in sensitiveHeaders)
        {
            request.Headers.Remove(header);
        }
    }

    private static void ScrubUser(SentryUser user)
    {
        // Only the opaque user id (a Guid) may identify the user.
        user.Email = null;
        user.Username = null;
        user.IpAddress = null;
        user.Other.Clear();
    }

    private static bool IsSensitiveHeader(string name) =>
        SensitiveHeaderFragments.Any(fragment => name.Contains(fragment, StringComparison.OrdinalIgnoreCase));
}
