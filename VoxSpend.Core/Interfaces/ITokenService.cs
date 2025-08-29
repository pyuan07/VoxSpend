using System.Security.Claims;
using VoxSpend.Data.Entities;

namespace VoxSpend.Core.Interfaces;

/// <summary>
/// Service for JWT token generation and validation
/// </summary>
public interface ITokenService
{
    /// <summary>
    /// Generates a JWT token for the specified user
    /// </summary>
    /// <param name="user">User to generate token for</param>
    /// <returns>JWT token string</returns>
    string GenerateJwtToken(User user);

    /// <summary>
    /// Generates a refresh token
    /// </summary>
    /// <returns>Refresh token string</returns>
    string GenerateRefreshToken();

    /// <summary>
    /// Extracts user ID from JWT token
    /// </summary>
    /// <param name="token">JWT token</param>
    /// <returns>User ID or null if invalid</returns>
    string? GetUserIdFromToken(string token);

    /// <summary>
    /// Validates a JWT token and returns claims principal
    /// </summary>
    /// <param name="token">JWT token to validate</param>
    /// <returns>Claims principal or null if invalid</returns>
    ClaimsPrincipal? ValidateToken(string token);

    /// <summary>
    /// Checks if a JWT token is expired
    /// </summary>
    /// <param name="token">JWT token to check</param>
    /// <returns>True if expired, false otherwise</returns>
    bool IsTokenExpired(string token);
}