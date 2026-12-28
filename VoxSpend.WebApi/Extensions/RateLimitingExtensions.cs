using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using System.Globalization;
using System.Net;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Threading.RateLimiting;
using VoxSpend.Core.Configuration;
using VoxSpend.WebApi.Configuration;

namespace VoxSpend.WebApi.Extensions;

/// <summary>
/// Extension methods for configuring rate limiting
/// </summary>
public static class RateLimitingExtensions
{
    public const string ProxySecretHeaderName = "X-VoxSpend-Proxy-Secret";

    private static readonly string[] PolicyNames =
        { "AuthPolicy", "RefreshPolicy", "RegisterPolicy", "DemoPolicy", "PasswordResetPolicy", "ApiPolicy", "GlobalPolicy" };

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
        services.AddOptions<RateLimitOptions>()
                .BindConfiguration(RateLimitOptions.SectionName)
                .ValidateDataAnnotations()
                .ValidateOnStart();

        // Get rate limiting options for immediate use
        var rateLimitOptions = new RateLimitOptions();
        configuration.GetSection(RateLimitOptions.SectionName).Bind(rateLimitOptions);
        var proxySharedSecret = ConfigurationPlaceholder.UsableOrNull(configuration["Proxy:SharedSecret"]);

        // When disabled, still register every policy name (as no-op limiters): endpoints carry
        // [EnableRateLimiting("...")], and the middleware throws for a policy name it doesn't know.
        if (!rateLimitOptions.General.Enabled)
        {
            services.AddRateLimiter(options =>
            {
                foreach (var policy in PolicyNames)
                {
                    options.AddPolicy(policy, _ => RateLimitPartition.GetNoLimiter(string.Empty));
                }
            });
            return services;
        }

        services.AddRateLimiter(options =>
        {
            // Configure policies using settings
            AddAuthPolicy(options, "AuthPolicy", rateLimitOptions.Auth, proxySharedSecret);
            AddAuthPolicy(options, "RefreshPolicy", rateLimitOptions.Refresh, proxySharedSecret);
            AddRegisterPolicy(options, "RegisterPolicy", rateLimitOptions.Register, proxySharedSecret);
            AddRegisterPolicy(options, "DemoPolicy", rateLimitOptions.Demo, proxySharedSecret);
            AddPasswordResetPolicy(options, rateLimitOptions.PasswordReset, proxySharedSecret);
            AddApiPolicy(options, rateLimitOptions.Api, proxySharedSecret);
            AddGlobalPolicy(options, rateLimitOptions.Global, proxySharedSecret);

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
    /// Adds an authentication policy (login and OAuth, or session refresh). Partitioned strictly by client IP
    /// so supplying an arbitrary valid JWT cannot bypass anonymous endpoint limits.
    /// </summary>
    private static void AddAuthPolicy(RateLimiterOptions options, string policyName, AuthPolicyOptions authOptions, string? proxySharedSecret)
    {
        options.AddPolicy(policyName, context =>
            RateLimitPartition.GetSlidingWindowLimiter(GetClientIpIdentifier(context, proxySharedSecret), _ => new SlidingWindowRateLimiterOptions
            {
                Window = TimeSpan.FromMinutes(authOptions.WindowMinutes),
                PermitLimit = authOptions.PermitLimit,
                SegmentsPerWindow = authOptions.SegmentsPerWindow,
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 0 // No queuing for auth endpoints
            }));
    }

    /// <summary>
    /// Adds an account-creation policy (signup, or demo accounts), partitioned strictly by client IP.
    /// </summary>
    private static void AddRegisterPolicy(RateLimiterOptions options, string policyName, RegisterPolicyOptions registerOptions, string? proxySharedSecret)
    {
        options.AddPolicy(policyName, context =>
            RateLimitPartition.GetFixedWindowLimiter(GetClientIpIdentifier(context, proxySharedSecret), _ => new FixedWindowRateLimiterOptions
            {
                Window = TimeSpan.FromHours(registerOptions.WindowHours),
                PermitLimit = registerOptions.PermitLimit,
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 0
            }));
    }

    /// <summary>
    /// Adds password reset policy, partitioned strictly by client IP.
    /// </summary>
    private static void AddPasswordResetPolicy(RateLimiterOptions options, PasswordResetPolicyOptions passwordOptions, string? proxySharedSecret)
    {
        options.AddPolicy("PasswordResetPolicy", context =>
            RateLimitPartition.GetFixedWindowLimiter(GetClientIpIdentifier(context, proxySharedSecret), _ => new FixedWindowRateLimiterOptions
            {
                Window = TimeSpan.FromMinutes(passwordOptions.WindowMinutes),
                PermitLimit = passwordOptions.PermitLimit,
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 0
            }));
    }

    /// <summary>
    /// Adds API policy for authenticated endpoints (token bucket for bursty traffic)
    /// </summary>
    private static void AddApiPolicy(RateLimiterOptions options, ApiPolicyOptions apiOptions, string? proxySharedSecret)
    {
        options.AddPolicy("ApiPolicy", context =>
            RateLimitPartition.GetTokenBucketLimiter(GetClientIdentifier(context, proxySharedSecret), _ => new TokenBucketRateLimiterOptions
            {
                TokenLimit = apiOptions.TokenLimit,
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = apiOptions.QueueLimit,
                ReplenishmentPeriod = TimeSpan.FromMinutes(apiOptions.ReplenishmentPeriodMinutes),
                TokensPerPeriod = apiOptions.TokensPerPeriod,
                AutoReplenishment = true
            }));
    }

    /// <summary>
    /// Adds global policy with fallback limits
    /// </summary>
    private static void AddGlobalPolicy(RateLimiterOptions options, GlobalPolicyOptions globalOptions, string? proxySharedSecret)
    {
        // Global limiter for all requests
        options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
            RateLimitPartition.GetFixedWindowLimiter(
                GetClientIdentifier(context, proxySharedSecret),
                key => new FixedWindowRateLimiterOptions
                {
                    Window = TimeSpan.FromMinutes(globalOptions.WindowMinutes),
                    PermitLimit = globalOptions.PermitLimit,
                    QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                    QueueLimit = 0
                })
        );

        // General API policy for non-auth endpoints
        options.AddPolicy("GlobalPolicy", context =>
            RateLimitPartition.GetFixedWindowLimiter(GetClientIdentifier(context, proxySharedSecret), _ => new FixedWindowRateLimiterOptions
            {
                Window = TimeSpan.FromMinutes(globalOptions.WindowMinutes),
                PermitLimit = globalOptions.GeneralApiLimit,
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 10
            }));
    }

    /// <summary>
    /// Handles rate limit rejection with custom response
    /// </summary>
    private static async Task HandleRateLimitRejection(
        OnRejectedContext context, 
        GeneralOptions generalOptions, 
        CancellationToken token)
    {
        var retryAfterSeconds = GetRetryAfterSeconds(context.Lease);
        context.HttpContext.Response.StatusCode = generalOptions.RejectionStatusCode;
        context.HttpContext.Response.ContentType = "application/json";
        context.HttpContext.Response.Headers.RetryAfter = retryAfterSeconds.ToString(CultureInfo.InvariantCulture);

        var response = new
        {
            Success = false,
            Message = GetRateLimitMessage(context.Lease, generalOptions.DefaultMessage),
            Data = (object?)null,
            RetryAfter = retryAfterSeconds
        };

        var json = System.Text.Json.JsonSerializer.Serialize(response, new System.Text.Json.JsonSerializerOptions
        {
            PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase
        });

        await context.HttpContext.Response.WriteAsync(json, token);
    }

    /// <summary>
    /// Gets client identifier for rate limiting (user ID when signed in, else IP address).
    /// </summary>
    public static string GetClientIdentifier(HttpContext context, string? proxySharedSecret = null)
    {
        // First try to get user ID for authenticated requests
        var userId = context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!string.IsNullOrEmpty(userId))
        {
            return $"user_{userId}";
        }

        return GetClientIpIdentifier(context, proxySharedSecret);
    }

    /// <summary>
    /// Gets IP-only client identifier for rate limiting anonymous auth endpoints.
    /// Trusts CF-Connecting-IP only when Proxy:SharedSecret matches X-VoxSpend-Proxy-Secret.
    /// </summary>
    public static string GetClientIpIdentifier(HttpContext context, string? proxySharedSecret = null)
    {
        var expectedSecret = proxySharedSecret ?? context.RequestServices?.GetService<IConfiguration>()?["Proxy:SharedSecret"];
        if (!string.IsNullOrEmpty(expectedSecret))
        {
            var presentedSecret = context.Request.Headers[ProxySecretHeaderName].FirstOrDefault();
            if (!string.IsNullOrEmpty(presentedSecret) && SecretsEqual(expectedSecret, presentedSecret))
            {
                var cfIp = context.Request.Headers["CF-Connecting-IP"].FirstOrDefault()?.Trim();
                if (!string.IsNullOrEmpty(cfIp) && IPAddress.TryParse(cfIp, out var parsedCfIp))
                {
                    return $"ip_{parsedCfIp}";
                }
            }
        }

        var ipAddress = context.Connection.RemoteIpAddress?.ToString();
        if (!string.IsNullOrEmpty(ipAddress))
        {
            return $"ip_{ipAddress}";
        }

        return "unknown";
    }

    private static bool SecretsEqual(string expected, string actual)
    {
        var expectedBytes = Encoding.UTF8.GetBytes(expected);
        var actualBytes = Encoding.UTF8.GetBytes(actual);
        return CryptographicOperations.FixedTimeEquals(expectedBytes, actualBytes);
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