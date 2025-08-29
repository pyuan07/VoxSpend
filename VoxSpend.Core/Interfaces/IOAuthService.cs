using VoxSpend.Core.Models.OAuth;
using VoxSpend.Data.Entities;

namespace VoxSpend.Core.Interfaces;

/// <summary>
/// Generic interface for OAuth authentication services
/// Supports multiple providers (Google, Microsoft, Facebook, etc.)
/// </summary>
public interface IOAuthService
{
    /// <summary>
    /// OAuth provider this service handles
    /// </summary>
    OAuthProvider Provider { get; }

    /// <summary>
    /// Gets the authorization URL for OAuth flow
    /// </summary>
    /// <param name="redirectUri">Callback URL after authorization</param>
    /// <param name="state">Optional state parameter for security</param>
    /// <returns>Authorization URL</returns>
    Task<string> GetAuthUrlAsync(string redirectUri, string? state = null);

    /// <summary>
    /// Handles OAuth callback and authenticates user
    /// </summary>
    /// <param name="code">Authorization code from OAuth provider</param>
    /// <param name="redirectUri">Redirect URI used in authorization</param>
    /// <param name="state">State parameter for validation</param>
    /// <returns>OAuth authentication result</returns>
    Task<OAuthResult> HandleCallbackAsync(string code, string redirectUri, string? state = null);

    /// <summary>
    /// Gets user information from OAuth provider
    /// </summary>
    /// <param name="code">Authorization code</param>
    /// <param name="redirectUri">Redirect URI</param>
    /// <returns>OAuth user information</returns>
    Task<OAuthUserInfo> GetUserInfoAsync(string code, string redirectUri);

    /// <summary>
    /// Links OAuth account to existing user
    /// </summary>
    /// <param name="userId">Existing user ID</param>
    /// <param name="code">Authorization code</param>
    /// <param name="redirectUri">Redirect URI</param>
    /// <returns>True if linking successful</returns>
    Task<bool> LinkAccountAsync(Guid userId, string code, string redirectUri);

    /// <summary>
    /// Checks if OAuth provider is configured and available
    /// </summary>
    /// <returns>True if available</returns>
    Task<bool> IsAvailableAsync();
}

/// <summary>
/// Factory for creating OAuth service instances
/// </summary>
public interface IOAuthServiceFactory
{
    /// <summary>
    /// Gets OAuth service for specified provider
    /// </summary>
    /// <param name="provider">OAuth provider</param>
    /// <returns>OAuth service instance</returns>
    IOAuthService GetService(OAuthProvider provider);

    /// <summary>
    /// Gets all available OAuth services
    /// </summary>
    /// <returns>Collection of available OAuth services</returns>
    IEnumerable<IOAuthService> GetAvailableServices();

    /// <summary>
    /// Checks if provider is supported and configured
    /// </summary>
    /// <param name="provider">OAuth provider to check</param>
    /// <returns>True if supported</returns>
    bool IsProviderSupported(OAuthProvider provider);
}