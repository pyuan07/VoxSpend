using System.Security.Claims;
using Sentry;
using Sentry.AspNetCore;
using Sentry.Extensibility;
using VoxSpend.Core.Exceptions;
using VoxSpend.WebApi.Monitoring;

namespace VoxSpend.WebApi.Extensions;

/// <summary>
/// Error monitoring via Sentry. Entirely disabled unless <c>Sentry:Dsn</c>
/// (env var <c>Sentry__Dsn</c>) is set.
/// </summary>
public static class MonitoringExtensions
{
    private const string SectionName = "Sentry";

    public static bool IsMonitoringEnabled(IConfiguration configuration) =>
        !string.IsNullOrWhiteSpace(configuration[$"{SectionName}:Dsn"]);

    public static WebApplicationBuilder AddVoxSpendMonitoring(this WebApplicationBuilder builder)
    {
        if (!IsMonitoringEnabled(builder.Configuration))
        {
            return builder;
        }

        var environmentName = builder.Environment.EnvironmentName;

        // Dsn, Environment, Release, SampleRate and TracesSampleRate bind from the "Sentry" section.
        builder.WebHost.UseSentry(options =>
        {
            if (string.IsNullOrWhiteSpace(options.Environment))
            {
                options.Environment = environmentName;
            }

            options.SendDefaultPii = false;
            options.MaxRequestBodySize = RequestSize.None;

            // ExceptionHandlingMiddleware logs every exception at Error level, which the
            // Sentry logging integration turns into an event. Domain exceptions map to 4xx
            // responses and are expected, so only unexpected (5xx) errors are reported.
            options.AddExceptionFilterForType<DomainException>();

            options.SetBeforeSend((sentryEvent, _) => SentryEventScrubber.ScrubEvent(sentryEvent));
            options.SetBeforeSendTransaction((transaction, _) => SentryEventScrubber.ScrubTransaction(transaction));
            options.SetBeforeBreadcrumb((breadcrumb, _) => SentryEventScrubber.ScrubBreadcrumb(breadcrumb));
        });

        return builder;
    }

    /// <summary>
    /// Tags the current Sentry scope with the authenticated user's id (never email or name).
    /// Must run after <c>UseAuthentication</c>.
    /// </summary>
    public static IApplicationBuilder UseVoxSpendMonitoring(this IApplicationBuilder app, IConfiguration configuration)
    {
        if (!IsMonitoringEnabled(configuration))
        {
            return app;
        }

        return app.Use(async (context, next) =>
        {
            var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (Guid.TryParse(userId, out var id))
            {
                SentrySdk.ConfigureScope(scope => scope.User = new SentryUser { Id = id.ToString() });
            }
            await next();
        });
    }
}
