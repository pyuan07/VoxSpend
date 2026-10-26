using VoxSpend.Core.DTOs;
using VoxSpend.Core.Models.OAuth;

namespace VoxSpend.Core.Interfaces
{
    /// <summary>
    /// Service for authentication and user management
    /// </summary>
    public interface IAuthService
    {
        Task<(string Token, string RefreshToken)> AuthenticateAsync(string email, string password);
        string? GetUserIdFromToken(string token);


        Task<bool> RegisterUserAsync(RegisterUserDto registerUserDto);
        Task<bool> VerifyEmailAsync(string email, string token);
        Task<bool> ForgotPasswordAsync(string email);
        Task<bool> ResetPasswordAsync(string token, string newPassword);
        Task<bool> ChangePasswordAsync(Guid userId, string currentPassword, string newPassword);

        Task<(string Token, string RefreshToken)> RefreshTokenAsync(string refreshToken);
        Task LogoutAsync(string? refreshToken);
        
        // Google OAuth methods (legacy - kept for backward compatibility)
        Task<string> GetGoogleAuthUrlAsync(string redirectUri);
        Task<(string Token, string RefreshToken)> AuthenticateGoogleUserAsync(string code, string redirectUri);
        Task<bool> LinkGoogleAccountAsync(Guid userId, string code, string redirectUri);
        
        // Generic OAuth methods
        Task<string> GetOAuthUrlAsync(OAuthProvider provider, string redirectUri);
        Task<(string Token, string RefreshToken)> AuthenticateOAuthUserAsync(OAuthProvider provider, string code, string redirectUri);
        Task<bool> LinkOAuthAccountAsync(OAuthProvider provider, Guid userId, string code, string redirectUri);
        IEnumerable<OAuthProvider> GetAvailableOAuthProviders();
    }
}