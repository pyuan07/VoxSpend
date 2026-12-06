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

        Task<bool> RegisterUserAsync(RegisterUserDto registerUserDto);
        Task<bool> ForgotPasswordAsync(string email);
        Task<bool> ResetPasswordAsync(string token, string newPassword);
        Task<bool> ChangePasswordAsync(Guid userId, string currentPassword, string newPassword);

        Task<(string Token, string RefreshToken)> RefreshTokenAsync(string refreshToken);
        Task LogoutAsync(string? refreshToken);

        /// <param name="state">
        /// Client-generated anti-CSRF value; the provider echoes it back on the redirect and the
        /// client must check it matches before exchanging the code.
        /// </param>
        Task<string> GetOAuthUrlAsync(OAuthProvider provider, string redirectUri, string state);
        Task<(string Token, string RefreshToken)> AuthenticateOAuthUserAsync(OAuthProvider provider, string code, string redirectUri);
        Task<bool> LinkOAuthAccountAsync(OAuthProvider provider, Guid userId, string code, string redirectUri);
    }
}