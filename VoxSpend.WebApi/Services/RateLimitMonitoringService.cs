using System.Collections.Concurrent;
using Microsoft.Extensions.Options;
using VoxSpend.WebApi.Configuration;

namespace VoxSpend.WebApi.Services;

/// <summary>
/// Service for monitoring and reporting rate limiting effectiveness
/// </summary>
public interface IRateLimitMonitoringService
{
    /// <summary>
    /// Gets current rate limiting statistics
    /// </summary>
    Task<RateLimitStatistics> GetStatisticsAsync();

    /// <summary>
    /// Gets rate limiting configuration summary
    /// </summary>
    RateLimitConfigSummary GetConfigurationSummary();

    /// <summary>
    /// Logs rate limit events for analysis
    /// </summary>
    Task LogRateLimitEventAsync(RateLimitEvent rateLimitEvent);
}

public class RateLimitMonitoringService : IRateLimitMonitoringService
{
    private readonly IOptions<RateLimitOptions> _rateLimitOptions;
    private readonly ILogger<RateLimitMonitoringService> _logger;
    private static readonly ConcurrentQueue<RateLimitEvent> _recentEvents = new();
    private static readonly object _statsLock = new();
    private static RateLimitStatistics _statistics = new();

    public RateLimitMonitoringService(
        IOptions<RateLimitOptions> rateLimitOptions,
        ILogger<RateLimitMonitoringService> logger)
    {
        _rateLimitOptions = rateLimitOptions;
        _logger = logger;
    }

    public Task<RateLimitStatistics> GetStatisticsAsync()
    {
        lock (_statsLock)
        {
            // Clean old events (keep only last 24 hours)
            var cutoff = DateTimeOffset.UtcNow.AddDays(-1);
            var recentEvents = _recentEvents.Where(e => e.Timestamp > cutoff).ToList();
            
            var statistics = new RateLimitStatistics
            {
                TotalRequests = recentEvents.Count,
                RateLimitedRequests = recentEvents.Count(e => e.WasRateLimited),
                RateLimitPercentage = recentEvents.Count > 0 
                    ? (double)recentEvents.Count(e => e.WasRateLimited) / recentEvents.Count * 100 
                    : 0,
                LastUpdated = DateTimeOffset.UtcNow,
                EventsByPolicy = recentEvents
                    .GroupBy(e => e.PolicyName)
                    .ToDictionary(g => g.Key, g => new PolicyStatistics
                    {
                        TotalRequests = g.Count(),
                        RateLimitedRequests = g.Count(e => e.WasRateLimited),
                        AverageRetryAfterSeconds = g.Where(e => e.RetryAfterSeconds.HasValue)
                                                   .Average(e => e.RetryAfterSeconds ?? 0)
                    }),
                TopBlockedIPs = recentEvents
                    .Where(e => e.WasRateLimited)
                    .GroupBy(e => e.ClientIdentifier)
                    .OrderByDescending(g => g.Count())
                    .Take(10)
                    .Select(g => new BlockedClient
                    {
                        ClientIdentifier = g.Key,
                        BlockedRequests = g.Count(),
                        LastBlocked = g.Max(e => e.Timestamp)
                    })
                    .ToList()
            };

            return Task.FromResult(statistics);
        }
    }

    public RateLimitConfigSummary GetConfigurationSummary()
    {
        var options = _rateLimitOptions.Value;
        
        return new RateLimitConfigSummary
        {
            Enabled = options.General.Enabled,
            EnableLogging = options.General.EnableLogging,
            Policies = new Dictionary<string, PolicyConfigSummary>
            {
                ["AuthPolicy"] = new PolicyConfigSummary
                {
                    Type = "SlidingWindow",
                    Limit = options.Auth.PermitLimit,
                    Window = $"{options.Auth.WindowMinutes} minutes",
                    Description = "Login, token refresh, OAuth endpoints"
                },
                ["RegisterPolicy"] = new PolicyConfigSummary
                {
                    Type = "FixedWindow",
                    Limit = options.Register.PermitLimit,
                    Window = $"{options.Register.WindowHours} hours",
                    Description = "User registration endpoint"
                },
                ["PasswordResetPolicy"] = new PolicyConfigSummary
                {
                    Type = "FixedWindow",
                    Limit = options.PasswordReset.PermitLimit,
                    Window = $"{options.PasswordReset.WindowMinutes} minutes",
                    Description = "Password reset and forgot password endpoints"
                },
                ["ApiPolicy"] = new PolicyConfigSummary
                {
                    Type = "TokenBucket",
                    Limit = options.Api.TokenLimit,
                    Window = $"Burst: {options.Api.TokenLimit}, Replenish: {options.Api.TokensPerPeriod}/min",
                    Description = "Authenticated API endpoints"
                },
                ["GlobalPolicy"] = new PolicyConfigSummary
                {
                    Type = "FixedWindow",
                    Limit = options.Global.GeneralApiLimit,
                    Window = $"{options.Global.WindowMinutes} minute",
                    Description = "General API endpoints"
                }
            },
            LastUpdated = DateTimeOffset.UtcNow
        };
    }

    public Task LogRateLimitEventAsync(RateLimitEvent rateLimitEvent)
    {
        _recentEvents.Enqueue(rateLimitEvent);

        // Keep only recent events to prevent memory leaks
        while (_recentEvents.Count > 10000)
        {
            _recentEvents.TryDequeue(out _);
        }

        if (rateLimitEvent.WasRateLimited && _rateLimitOptions.Value.General.EnableLogging)
        {
            _logger.LogWarning(
                "Rate limit triggered - Policy: {PolicyName}, Client: {ClientIdentifier}, Endpoint: {Endpoint}, RetryAfter: {RetryAfter}s",
                rateLimitEvent.PolicyName,
                rateLimitEvent.ClientIdentifier,
                rateLimitEvent.Endpoint,
                rateLimitEvent.RetryAfterSeconds);
        }

        return Task.CompletedTask;
    }
}

#region Data Models

public class RateLimitStatistics
{
    public int TotalRequests { get; set; }
    public int RateLimitedRequests { get; set; }
    public double RateLimitPercentage { get; set; }
    public DateTimeOffset LastUpdated { get; set; }
    public Dictionary<string, PolicyStatistics> EventsByPolicy { get; set; } = new();
    public List<BlockedClient> TopBlockedIPs { get; set; } = new();
}

public class PolicyStatistics
{
    public int TotalRequests { get; set; }
    public int RateLimitedRequests { get; set; }
    public double AverageRetryAfterSeconds { get; set; }
}

public class BlockedClient
{
    public string ClientIdentifier { get; set; } = string.Empty;
    public int BlockedRequests { get; set; }
    public DateTimeOffset LastBlocked { get; set; }
}

public class RateLimitConfigSummary
{
    public bool Enabled { get; set; }
    public bool EnableLogging { get; set; }
    public Dictionary<string, PolicyConfigSummary> Policies { get; set; } = new();
    public DateTimeOffset LastUpdated { get; set; }
}

public class PolicyConfigSummary
{
    public string Type { get; set; } = string.Empty;
    public int Limit { get; set; }
    public string Window { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}

public class RateLimitEvent
{
    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.UtcNow;
    public string PolicyName { get; set; } = string.Empty;
    public string ClientIdentifier { get; set; } = string.Empty;
    public string Endpoint { get; set; } = string.Empty;
    public bool WasRateLimited { get; set; }
    public int? RetryAfterSeconds { get; set; }
}

#endregion