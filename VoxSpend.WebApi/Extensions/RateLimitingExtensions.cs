using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using System.Threading.RateLimiting;
using VoxSpend.WebApi.Configuration;

namespace VoxSpend.WebApi.Extensions;

/// <summary>
/// Extension methods for configuring rate limiting
/// </summary>
public static class RateLimitingExtensions
{
    /// <summary>
    /// Adds comprehensive rate limiting with configuration-based policies
    /// </summary>
    /// <param name="services">The service collection</param>
    /// <param name="configuration">The configuration</param>
    /// <returns>The service collection for chaining</returns>
    public static IServiceCollection AddVoxSpendRateLimiting(
        this IServiceCollection services, 
        IConfiguration configuration)
    {
        // Configure options with validation
        services.Configure<RateLimitOptions>(configuration.GetSection(RateLimitOptions.SectionName));
        services.AddOptions<RateLimitOptions>()
                .BindConfiguration(RateLimitOptions.SectionName)
                .ValidateDataAnnotations()
                .ValidateOnStart();

        // Get rate limiting options for immediate use
        var rateLimitOptions = new RateLimitOptions();
        configuration.GetSection(RateLimitOptions.SectionName).Bind(rateLimitOptions);

        // Skip if disabled
        if (!rateLimitOptions.General.Enabled)
        {
            return services;
        }

        services.AddRateLimiter(options =>
        {
            // Configure policies using settings
            AddAuthPolicy(options, rateLimitOptions.Auth);
            AddRegisterPolicy(options, rateLimitOptions.Register);
            AddPasswordResetPolicy(options, rateLimitOptions.PasswordReset);
            AddApiPolicy(options, rateLimitOptions.Api);
            AddGlobalPolicy(options, rateLimitOptions.Global);

            // Configure global settings
            options.RejectionStatusCode = rateLimitOptions.General.RejectionStatusCode;
            
            // Custom rejection response
            options.OnRejected = async (context, token) =>
            {
                await HandleRateLimitRejection(context, rateLimitOptions.General, token);
            };
        });

        return services;
    }

    /// <summary>
    /// Adds authentication policy (login, refresh token, OAuth)
    /// </summary>
    private static void AddAuthPolicy(RateLimiterOptions options, AuthPolicyOptions authOptions)
    {
        options.AddSlidingWindowLimiter("AuthPolicy", config =>
        {
            config.Window = TimeSpan.FromMinutes(authOptions.WindowMinutes);
            config.PermitLimit = authOptions.PermitLimit;
            config.SegmentsPerWindow = authOptions.SegmentsPerWindow;
            config.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
            config.QueueLimit = 0; // No queuing for auth endpoints
        });
    }

    /// <summary>
    /// Adds registration policy (user signup)
    /// </summary>
    private static void AddRegisterPolicy(RateLimiterOptions options, RegisterPolicyOptions registerOptions)
    {
        options.AddFixedWindowLimiter("RegisterPolicy", config =>
        {
            config.Window = TimeSpan.FromHours(registerOptions.WindowHours);
            config.PermitLimit = registerOptions.PermitLimit;
            config.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
            config.QueueLimit = 0; // No queuing
        });
    }

    /// <summary>
    /// Adds password reset policy
    /// </summary>
    private static void AddPasswordResetPolicy(RateLimiterOptions options, PasswordResetPolicyOptions passwordOptions)
    {
        options.AddFixedWindowLimiter("PasswordResetPolicy", config =>
        {
            config.Window = TimeSpan.FromMinutes(passwordOptions.WindowMinutes);
            config.PermitLimit = passwordOptions.PermitLimit;
            config.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
            config.QueueLimit = 0; // No queuing
        });
    }

    /// <summary>
    /// Adds API policy for authenticated endpoints (token bucket for bursty traffic)
    /// </summary>
    private static void AddApiPolicy(RateLimiterOptions options, ApiPolicyOptions apiOptions)
    {
        options.AddTokenBucketLimiter("ApiPolicy", config =>
        {
            config.TokenLimit = apiOptions.TokenLimit;
            config.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
            config.QueueLimit = apiOptions.QueueLimit;
            config.ReplenishmentPeriod = TimeSpan.FromMinutes(apiOptions.ReplenishmentPeriodMinutes);
            config.TokensPerPeriod = apiOptions.TokensPerPeriod;
            config.AutoReplenishment = true;
        });
    }

    /// <summary>
    /// Adds global policy with fallback limits
    /// </summary>
    private static void AddGlobalPolicy(RateLimiterOptions options, GlobalPolicyOptions globalOptions)
    {
        // Global limiter for all requests
        options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
            RateLimitPartition.GetFixedWindowLimiter(
                GetClientIdentifier(context),
                key => new FixedWindowRateLimiterOptions
                {
                    Window = TimeSpan.FromMinutes(globalOptions.WindowMinutes),
                    PermitLimit = globalOptions.PermitLimit,
                    QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                    QueueLimit = 0
                })
        );

        // General API policy for non-auth endpoints
        options.AddFixedWindowLimiter("GlobalPolicy", config =>
        {
            config.Window = TimeSpan.FromMinutes(globalOptions.WindowMinutes);
            config.PermitLimit = globalOptions.GeneralApiLimit;
            config.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
            config.QueueLimit = 10;
        });
    }

    /// <summary>
    /// Handles rate limit rejection with custom response
    /// </summary>
    private static async Task HandleRateLimitRejection(
        OnRejectedContext context, 
        GeneralOptions generalOptions, 
        CancellationToken token)
    {
        context.HttpContext.Response.StatusCode = generalOptions.RejectionStatusCode;
        context.HttpContext.Response.ContentType = "application/json";

        var response = new
        {
            Success = false,
            Message = GetRateLimitMessage(context.Lease, generalOptions.DefaultMessage),
            Data = (object?)null,
            RetryAfter = GetRetryAfterSeconds(context.Lease)
        };

        var json = System.Text.Json.JsonSerializer.Serialize(response, new System.Text.Json.JsonSerializerOptions
        {
            PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase
        });

        await context.HttpContext.Response.WriteAsync(json, token);
    }

    /// <summary>
    /// Gets client identifier for rate limiting (user ID or IP address)
    /// </summary>
    public static string GetClientIdentifier(HttpContext context)
    {
        // First try to get user ID for authenticated requests
        var userId = context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!string.IsNullOrEmpty(userId))
        {
            return $"user_{userId}";
        }

        // Fall back to IP address for anonymous requests
        var ipAddress = context.Connection.RemoteIpAddress?.ToString();
        if (!string.IsNullOrEmpty(ipAddress))
        {
            return $"ip_{ipAddress}";
        }

        // Ultimate fallback
        return "unknown";
    }

    /// <summary>
    /// Gets appropriate error message from rate limit lease
    /// </summary>
    private static string GetRateLimitMessage(RateLimitLease lease, string defaultMessage)
    {
        return lease.TryGetMetadata(MetadataName.ReasonPhrase, out var reason) && reason is string reasonString
            ? $"Rate limit exceeded: {reasonString}. Please try again later."
            : defaultMessage;
    }

    /// <summary>
    /// Gets retry-after seconds from rate limit lease
    /// </summary>
    private static int GetRetryAfterSeconds(RateLimitLease lease)
    {
        if (lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfterMetadata) &&
            retryAfterMetadata is TimeSpan retryAfter)
        {
            return (int)Math.Ceiling(retryAfter.TotalSeconds);
        }

        return 60; // Default to 1 minute
    }
}