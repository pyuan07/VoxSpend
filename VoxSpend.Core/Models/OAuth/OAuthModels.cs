namespace VoxSpend.Core.Models.OAuth;

/// <summary>
/// Supported OAuth providers
/// </summary>
public enum OAuthProvider
{
    Google,
    Microsoft,
    Facebook,
    GitHub
}

/// <summary>
/// User information returned from OAuth providers
/// </summary>
public class OAuthUserInfo
{
    /// <summary>
    /// Provider-specific user ID
    /// </summary>
    public required string Id { get; set; }

    /// <summary>
    /// User's email address
    /// </summary>
    public required string Email { get; set; }

    /// <summary>
    /// User's full name
    /// </summary>
    public string? Name { get; set; }

    /// <summary>
    /// User's first name
    /// </summary>
    public string? FirstName { get; set; }

    /// <summary>
    /// User's last name
    /// </summary>
    public string? LastName { get; set; }

    /// <summary>
    /// User's profile picture URL
    /// </summary>
    public string? PictureUrl { get; set; }

    /// <summary>
    /// User's locale (for currency detection)
    /// </summary>
    public string? Locale { get; set; }

    /// <summary>
    /// Whether email is verified by the provider
    /// </summary>
    public bool EmailVerified { get; set; }

    /// <summary>
    /// OAuth provider that provided this information
    /// </summary>
    public OAuthProvider Provider { get; set; }
}

/// <summary>
/// Result of OAuth authentication operation
/// </summary>
public class OAuthResult
{
    /// <summary>
    /// Whether the operation was successful
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// User information from OAuth provider
    /// </summary>
    public OAuthUserInfo? UserInfo { get; set; }

    /// <summary>
    /// JWT access token (if authentication successful)
    /// </summary>
    public string? AccessToken { get; set; }

    /// <summary>
    /// Refresh token (if authentication successful)
    /// </summary>
    public string? RefreshToken { get; set; }

    /// <summary>
    /// Error message (if operation failed)
    /// </summary>
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// Whether this is a new user registration
    /// </summary>
    public bool IsNewUser { get; set; }
}

/// <summary>
/// Configuration for OAuth providers
/// </summary>
public class OAuthConfig
{
    /// <summary>
    /// OAuth provider
    /// </summary>
    public OAuthProvider Provider { get; set; }

    /// <summary>
    /// Client ID from OAuth provider
    /// </summary>
    public required string ClientId { get; set; }

    /// <summary>
    /// Client secret from OAuth provider
    /// </summary>
    public required string ClientSecret { get; set; }

    /// <summary>
    /// Scopes to request from OAuth provider
    /// </summary>
    public string[] Scopes { get; set; } = Array.Empty<string>();

    /// <summary>
    /// Whether this provider is enabled
    /// </summary>
    public bool Enabled { get; set; } = true;
}