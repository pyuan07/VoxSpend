using System.ComponentModel.DataAnnotations;

namespace VoxSpend.WebApi.Configuration;

/// <summary>
/// Configuration options for rate limiting policies
/// </summary>
public class RateLimitOptions : IValidatableObject
{
    public const string SectionName = "RateLimiting";

    /// <summary>
    /// Authentication endpoint rate limiting
    /// </summary>
    public AuthPolicyOptions Auth { get; set; } = new();

    /// <summary>
    /// User registration rate limiting
    /// </summary>
    public RegisterPolicyOptions Register { get; set; } = new();

    /// <summary>
    /// "Try the demo" rate limiting. Per day, because demo accounts live that long: one address must not be
    /// able to take every place (<c>Demo:MaxActiveAccounts</c>).
    /// </summary>
    public RegisterPolicyOptions Demo { get; set; } = new() { PermitLimit = 10, WindowHours = 24 };

    /// <summary>
    /// Session refresh rate limiting. Every page load refreshes once, and the token is a long random value
    /// that can't be guessed, so this is far looser than sign-in.
    /// </summary>
    public AuthPolicyOptions Refresh { get; set; } = new() { PermitLimit = 60 };

    /// <summary>
    /// Password reset rate limiting
    /// </summary>
    public PasswordResetPolicyOptions PasswordReset { get; set; } = new();

    /// <summary>
    /// API endpoint rate limiting for authenticated users
    /// </summary>
    public ApiPolicyOptions Api { get; set; } = new();

    /// <summary>
    /// Global rate limiting fallback
    /// </summary>
    public GlobalPolicyOptions Global { get; set; } = new();

    /// <summary>
    /// General rate limiting settings
    /// </summary>
    public GeneralOptions General { get; set; } = new();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var nested = new (string Name, object? Instance)[]
        {
            (nameof(Auth), Auth),
            (nameof(Register), Register),
            (nameof(Demo), Demo),
            (nameof(Refresh), Refresh),
            (nameof(PasswordReset), PasswordReset),
            (nameof(Api), Api),
            (nameof(Global), Global),
            (nameof(General), General),
        };

        var results = new List<ValidationResult>();
        foreach (var (name, instance) in nested)
        {
            if (instance == null)
            {
                results.Add(new ValidationResult($"{name} options must not be null.", new[] { name }));
                continue;
            }

            var nestedResults = new List<ValidationResult>();
            Validator.TryValidateObject(instance, new ValidationContext(instance), nestedResults, validateAllProperties: true);
            foreach (var r in nestedResults)
            {
                var members = r.MemberNames.Select(m => $"{name}.{m}").ToArray();
                results.Add(new ValidationResult(r.ErrorMessage, members.Length > 0 ? members : new[] { name }));
            }
        }

        return results;
    }
}

public class AuthPolicyOptions
{
    /// <summary>
    /// Number of login attempts allowed
    /// </summary>
    [Range(1, 100)]
    public int PermitLimit { get; set; } = 5;

    /// <summary>
    /// Time window in minutes for rate limiting
    /// </summary>
    [Range(1, 1440)] // 1 minute to 24 hours
    public int WindowMinutes { get; set; } = 15;

    /// <summary>
    /// Number of segments for sliding window
    /// </summary>
    [Range(1, 10)]
    public int SegmentsPerWindow { get; set; } = 3;
}

public class RegisterPolicyOptions
{
    /// <summary>
    /// Number of registrations allowed
    /// </summary>
    [Range(1, 50)]
    public int PermitLimit { get; set; } = 3;

    /// <summary>
    /// Time window in hours for rate limiting
    /// </summary>
    [Range(1, 168)] // 1 hour to 7 days
    public int WindowHours { get; set; } = 1;
}

public class PasswordResetPolicyOptions
{
    /// <summary>
    /// Number of password reset attempts allowed
    /// </summary>
    [Range(1, 20)]
    public int PermitLimit { get; set; } = 3;

    /// <summary>
    /// Time window in minutes for rate limiting
    /// </summary>
    [Range(5, 1440)] // 5 minutes to 24 hours
    public int WindowMinutes { get; set; } = 30;
}

public class ApiPolicyOptions
{
    /// <summary>
    /// Maximum burst capacity (token bucket)
    /// </summary>
    [Range(10, 1000)]
    public int TokenLimit { get; set; } = 50;

    /// <summary>
    /// Tokens added per replenishment period
    /// </summary>
    [Range(1, 500)]
    public int TokensPerPeriod { get; set; } = 20;

    /// <summary>
    /// Replenishment period in minutes
    /// </summary>
    [Range(1, 60)]
    public int ReplenishmentPeriodMinutes { get; set; } = 1;

    /// <summary>
    /// Queue limit for requests
    /// </summary>
    [Range(0, 50)]
    public int QueueLimit { get; set; } = 5;
}

public class GlobalPolicyOptions
{
    /// <summary>
    /// Global requests per minute limit
    /// </summary>
    [Range(50, 10000)]
    public int PermitLimit { get; set; } = 200;

    /// <summary>
    /// Time window in minutes
    /// </summary>
    [Range(1, 60)]
    public int WindowMinutes { get; set; } = 1;

    /// <summary>
    /// General API limit (non-auth endpoints)
    /// </summary>
    [Range(10, 1000)]
    public int GeneralApiLimit { get; set; } = 100;
}

public class GeneralOptions
{
    /// <summary>
    /// Enable rate limiting globally
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// Enable detailed logging
    /// </summary>
    public bool EnableLogging { get; set; } = false;

    /// <summary>
    /// HTTP status code to return when rate limited
    /// </summary>
    [Range(400, 599)]
    public int RejectionStatusCode { get; set; } = 429;

    /// <summary>
    /// Custom error message for rate limiting
    /// </summary>
    public string DefaultMessage { get; set; } = "Rate limit exceeded. Please try again later.";
}