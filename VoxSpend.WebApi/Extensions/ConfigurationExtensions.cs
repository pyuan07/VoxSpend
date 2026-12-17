using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Configuration.Json;
using VoxSpend.Core.Configuration;

namespace VoxSpend.WebApi.Extensions;

public static class ConfigurationExtensions
{
    internal const string LocalSettingsFile = "appsettings.Local.json";

    /// <summary>
    /// Adds the optional, gitignored appsettings.Local.json right after the appsettings.{Environment}.json file,
    /// so it overrides the tracked appsettings files but never user-secrets, environment variables or the
    /// command line (a stray copy on a server cannot silently replace the real connection string or secrets).
    /// </summary>
    public static ConfigurationManager AddLocalSettingsFile(this ConfigurationManager configuration)
    {
        IConfigurationBuilder builder = configuration;
        var source = new JsonConfigurationSource { Path = LocalSettingsFile, Optional = true, ReloadOnChange = true };
        source.ResolveFileProvider();

        var lastAppSettings = builder.Sources
            .Select((s, i) => (s, i))
            .LastOrDefault(x => x.s is JsonConfigurationSource { Path: { } path }
                && path.StartsWith("appsettings", StringComparison.OrdinalIgnoreCase));

        if (lastAppSettings.s is null)
            builder.Sources.Add(source);
        else
            builder.Sources.Insert(lastAppSettings.i + 1, source);

        return configuration;
    }

    private static readonly Regex PlaceholderPattern =
        new(@"\$\{([A-Za-z0-9_]+)\}", RegexOptions.Compiled, TimeSpan.FromSeconds(1));

    /// <summary>
    /// Resolves "${ENV_VAR}" placeholders in configuration values (as used in appsettings.Production.json)
    /// from environment variables. .NET configuration does not do this natively, so without it the literal
    /// text "${DATABASE_URL}" would be used as the connection string.
    /// Unresolved placeholders are left as-is so <see cref="ValidateVoxSpendConfiguration"/> can report them.
    /// </summary>
    public static ConfigurationManager ExpandEnvironmentPlaceholders(this ConfigurationManager configuration)
    {
        var resolved = new Dictionary<string, string?>();

        foreach (var (key, value) in configuration.AsEnumerable())
        {
            if (string.IsNullOrEmpty(value) || !value.Contains("${"))
                continue;

            var expanded = PlaceholderPattern.Replace(value, match =>
                Environment.GetEnvironmentVariable(match.Groups[1].Value) ?? match.Value);

            if (expanded != value)
                resolved[key] = expanded;
        }

        if (resolved.Count > 0)
            configuration.AddInMemoryCollection(resolved);

        return configuration;
    }

    /// <summary>
    /// Fails fast at startup when required secrets are missing or still placeholders,
    /// instead of failing on the first request that needs them.
    /// </summary>
    public static void ValidateVoxSpendConfiguration(this IConfiguration configuration, IHostEnvironment environment)
    {
        var errors = new List<string>();

        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (IsMissingOrPlaceholder(connectionString))
            errors.Add("ConnectionStrings:DefaultConnection is not set (env: ConnectionStrings__DefaultConnection or DATABASE_URL).");

        var jwtSecret = configuration["JwtSettings:Secret"];
        if (IsMissingOrPlaceholder(jwtSecret))
            errors.Add("JwtSettings:Secret is not set (env: JwtSettings__Secret or JWT_SECRET).");
        else if (Encoding.UTF8.GetByteCount(jwtSecret!) < 32)
            errors.Add("JwtSettings:Secret must be at least 32 bytes (256 bits) for HMAC-SHA256.");

        // Password-reset emails link to the frontend; without this they would point at localhost
        var frontendUrl = configuration["App:FrontendUrl"] ?? configuration["FRONTEND_URL"];
        if (!environment.IsDevelopment())
        {
            if (IsMissingOrPlaceholder(frontendUrl))
                errors.Add("FRONTEND_URL (or App:FrontendUrl) is not set; password-reset links need the frontend's address.");
            else if (!Uri.TryCreate(frontendUrl, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
                errors.Add($"FRONTEND_URL must be an absolute https URL (got '{frontendUrl}').");
        }

        var sendGridKey = configuration["Email:SendGrid:ApiKey"];
        if (!IsMissingOrPlaceholder(sendGridKey) && string.IsNullOrWhiteSpace(configuration["Email:FromAddress"]))
            errors.Add("Email:FromAddress must be set to a SendGrid-verified sender when Email:SendGrid:ApiKey is configured.");

        // Users' own AI keys are encrypted with this; an unusable value would silently disable the feature
        var apiKeyEncryptionKey = configuration[VoxSpend.Core.Services.UserAi.AesGcmApiKeyProtector.ConfigKey];
        if (!IsMissingOrPlaceholder(apiKeyEncryptionKey)
            && VoxSpend.Core.Services.UserAi.AesGcmApiKeyProtector.ParseKey(apiKeyEncryptionKey) == null)
            errors.Add("ApiKeyEncryption:Key must be 32 bytes in base64 (generate with: openssl rand -base64 32).");

        // Voice pipeline: an unknown provider, or vertex_ai without a project, would only fail on the first recording
        errors.AddRange(VoxSpend.Core.Services.AudioPipeline.AudioPipelineOptions.FromConfiguration(configuration).Validate());

        if (errors.Count > 0)
        {
            throw new InvalidOperationException(
                $"Invalid configuration for environment '{environment.EnvironmentName}':{Environment.NewLine}- " +
                string.Join($"{Environment.NewLine}- ", errors));
        }
    }

    private static bool IsMissingOrPlaceholder(string? value) =>
        !ConfigurationPlaceholder.IsUsable(value);
}
