using System.Text.RegularExpressions;
using Sentry;

namespace VoxSpend.WebApi.Monitoring;

/// <summary>
/// Removes personal and secret data from Sentry payloads before they leave the server.
/// Request bodies can hold users' spoken transactions (audio, transcripts, amounts),
/// headers and cookies hold JWTs and refresh tokens, and query strings can hold
/// OAuth codes or third-party API keys, so none of those are ever sent. Log messages
/// written by our own code can contain emails, amounts or reset links, so only their
/// templates are sent, never the formatted values.
/// </summary>
public static class SentryEventScrubber
{
    public const string Filtered = "[Filtered]";

    private static readonly string[] SensitiveHeaderFragments =
    {
        "authorization", "cookie", "token", "api-key", "apikey", "secret",
        // The referrer can be a reset-password or OAuth callback URL; the others carry client IPs.
        "referer", "forwarded", "x-real-ip", "cf-connecting-ip", "true-client-ip",
        "client-ip", "clientip", "x-original-for", "x-original-url", "x-rewrite-url"
    };

    private const string AppLoggerPrefix = "VoxSpend.";

    private static readonly Regex TemplatePlaceholderPattern = new(
        @"\{@?([^{}:,]+)[^{}]*\}",
        RegexOptions.Compiled | RegexOptions.CultureInvariant,
        TimeSpan.FromMilliseconds(100));

    // A '?' followed by key=value pairs, e.g. "/callback?code=abc&state=xyz".
    private static readonly Regex QueryStringPattern = new(
        @"\?[^\s""'<>]*=[^\s""'<>]*",
        RegexOptions.Compiled | RegexOptions.CultureInvariant,
        TimeSpan.FromMilliseconds(100));

    public static SentryEvent ScrubEvent(SentryEvent sentryEvent)
    {
        ScrubRequest(sentryEvent.Request);
        ScrubUser(sentryEvent.User);
        ScrubLogMessage(sentryEvent);
        ScrubExceptions(sentryEvent);
        return sentryEvent;
    }

    private static void ScrubExceptions(SentryEvent sentryEvent)
    {
        if (sentryEvent.SentryExceptions == null)
        {
            return;
        }

        foreach (var ex in sentryEvent.SentryExceptions)
        {
            ex.Value = StripQueryStrings(ex.Value);
        }
    }

    public static SentryTransaction ScrubTransaction(SentryTransaction transaction)
    {
        ScrubRequest(transaction.Request);
        ScrubUser(transaction.User);
        foreach (var span in transaction.Spans)
        {
            span.Description = StripQueryStrings(span.Description);
            foreach (var key in span.Data.Keys.ToList())
            {
                if (span.Data[key] is string str)
                {
                    span.SetData(key, StripQueryStrings(str)!);
                }
            }
        }
        return transaction;
    }

    public static Breadcrumb? ScrubBreadcrumb(Breadcrumb breadcrumb)
    {
        // Our own log lines (transfers with amounts, dev emails with reset links) are not
        // safe to send, and breadcrumbs keep no template to fall back to. Framework logs stay.
        if (breadcrumb.Category?.StartsWith(AppLoggerPrefix, StringComparison.Ordinal) == true)
        {
            return null;
        }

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

    /// <summary>
    /// The logging integration sends the formatted message and turns each structured
    /// property into a tag. Keep the template (e.g. "Transferred {Amount} ...") and drop the values.
    /// </summary>
    private static void ScrubLogMessage(SentryEvent sentryEvent)
    {
        var template = sentryEvent.Message?.Message;
        if (string.IsNullOrEmpty(template))
        {
            return;
        }

        sentryEvent.Message!.Formatted = template;
        sentryEvent.Message.Params = null;
        foreach (Match placeholder in TemplatePlaceholderPattern.Matches(template))
        {
            sentryEvent.UnsetTag(placeholder.Groups[1].Value.Trim());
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
