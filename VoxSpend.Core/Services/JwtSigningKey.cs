using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace VoxSpend.Core.Services;

/// <summary>
/// The key that signs and validates JWT access tokens. Used by both token creation and the auth middleware,
/// so they always agree on the bytes.
/// </summary>
/// <remarks>
/// The secret must come from the environment (<c>JwtSettings__Secret</c>, or <c>JWT_SECRET</c> through the
/// placeholder in appsettings.Production.json) or user secrets. Never commit a real value to an appsettings file.
/// </remarks>
public static class JwtSigningKey
{
    public const string ConfigurationKey = "JwtSettings:Secret";

    /// <summary>HS256 needs a key of at least 256 bits.</summary>
    private const int MinimumBytes = 32;

    public static SymmetricSecurityKey FromConfiguration(IConfiguration configuration)
    {
        var secret = configuration[ConfigurationKey];
        if (string.IsNullOrWhiteSpace(secret) || secret.StartsWith("${", StringComparison.Ordinal))
            throw new InvalidOperationException(
                $"The JWT secret is not set. Provide it with the JwtSettings__Secret or JWT_SECRET environment variable (at least {MinimumBytes} bytes).");

        var bytes = Encoding.UTF8.GetBytes(secret);
        if (bytes.Length < MinimumBytes)
            throw new InvalidOperationException($"The JWT secret must be at least {MinimumBytes} bytes long.");

        return new SymmetricSecurityKey(bytes);
    }
}
