using VoxSpend.Core.DTOs;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Models.OAuth;

namespace VoxSpend.Core.Services
{
    /// <summary>
    /// Authentication service - orchestrates specialized services
    /// Clean, focused, and maintainable
    /// </summary>
    public class AuthService : IAuthService
    {
        private readonly IUserService _userService;
        private readonly ITokenService _tokenService;
        private readonly IPasswordService _passwordService;
        private readonly IOAuthServiceFactory _oauthServiceFactory;
        private readonly IRefreshTokenService _refreshTokenService;

        public AuthService(
            IUserService userService, 
            ITokenService tokenService,
            IPasswordService passwordService,
            IOAuthServiceFactory oauthServiceFactory,
            IRefreshTokenService refreshTokenService)
        {
            _userService = userService ?? throw new ArgumentNullException(nameof(userService));
            _tokenService = tokenService ?? throw new ArgumentNullException(nameof(tokenService));
            _passwordService = passwordService ?? throw new ArgumentNullException(nameof(passwordService));
            _oauthServiceFactory = oauthServiceFactory ?? throw new ArgumentNullException(nameof(oauthServiceFactory));
            _refreshTokenService = refreshTokenService ?? throw new ArgumentNullException(nameof(refreshTokenService));
        }

        #region Core Authentication

        public async Task<(string Token, string RefreshToken)> AuthenticateAsync(string email, string password)
        {
            var user = await _userService.GetUserByEmailAsync(email);
            if (user == null)
            {
                throw new UnauthorizedAccessException("Invalid email or password");
            }

            if (!_passwordService.VerifyPasswordHash(password, user.PasswordHash))
            {
                throw new UnauthorizedAccessException("Invalid email or password");
            }

            // We hold the verified plaintext now, so upgrade legacy/weaker hashes in the same save
            if (_passwordService.NeedsRehash(user.PasswordHash))
            {
                user.PasswordHash = _passwordService.CreatePasswordHash(password);
            }

            // Update last login
            user.LastLogin = DateTimeOffset.UtcNow;
            await _userService.UpdateUser(user);

            // Generate tokens
            var token = _tokenService.GenerateJwtToken(user);
            var refreshToken = await _refreshTokenService.IssueAsync(user.Id);

            return (token, refreshToken);
        }

        public async Task<(string Token, string RefreshToken)> RefreshTokenAsync(string refreshToken)
        {
            // Revokes the presented token and issues its replacement (throws if invalid, expired or reused)
            var (userId, newRefreshToken) = await _refreshTokenService.RotateAsync(refreshToken);

            var user = await _userService.GetUserByIdAsync(userId);
            if (user == null)
            {
                await _refreshTokenService.RevokeAllForUserAsync(userId);
                throw new UnauthorizedAccessException("User not found");
            }

            var newToken = _tokenService.GenerateJwtToken(user);

            // Update last login
            user.LastLogin = DateTimeOffset.UtcNow;
            await _userService.UpdateUser(user);

            return (newToken, newRefreshToken);
        }

        public async Task LogoutAsync(string? refreshToken)
        {
            if (!string.IsNullOrEmpty(refreshToken))
            {
                await _refreshTokenService.RevokeAsync(refreshToken);
            }
        }

        #endregion

        #region User Registration

        public async Task<bool> RegisterUserAsync(RegisterUserDto registerUserDto)
        {
            // Validate password
            var passwordValidation = _passwordService.ValidatePassword(registerUserDto.Password);
            if (!passwordValidation.IsValid)
            {
                throw new ArgumentException($"Password validation failed: {string.Join(", ", passwordValidation.ErrorMessages)}");
            }

            string passwordHash = _passwordService.CreatePasswordHash(registerUserDto.Password);

            await _userService.CreateUserAsync(registerUserDto.Email, registerUserDto.Username, passwordHash, registerUserDto.DefaultCurrency);
            return true;
        }

        #endregion

        #region Password Management (Delegated to PasswordService)

        public async Task<bool> ChangePasswordAsync(Guid userId, string currentPassword, string newPassword)
        {
            // PasswordService revokes all of the user's refresh tokens on success
            return await _passwordService.ChangePasswordAsync(userId, currentPassword, newPassword);
        }

        public async Task<bool> ForgotPasswordAsync(string email)
        {
            return await _passwordService.ForgotPasswordAsync(email);
        }

        public async Task<bool> ResetPasswordAsync(string token, string newPassword)
        {
            return await _passwordService.ResetPasswordAsync(token, newPassword);
        }

        #endregion

        #region OAuth

        /// <summary>
        /// Get OAuth URL for any supported provider
        /// </summary>
        public async Task<string> GetOAuthUrlAsync(OAuthProvider provider, string redirectUri, string state)
        {
            var oauthService = _oauthServiceFactory.GetService(provider);
            return await oauthService.GetAuthUrlAsync(redirectUri, state);
        }

        /// <summary>
        /// Authenticate user with any OAuth provider
        /// </summary>
        public async Task<(string Token, string RefreshToken)> AuthenticateOAuthUserAsync(OAuthProvider provider, string code, string redirectUri)
        {
            var oauthService = _oauthServiceFactory.GetService(provider);
            var oauthResult = await oauthService.HandleCallbackAsync(code, redirectUri);

            if (!oauthResult.Success)
            {
                // The message is written for the user (OAuthServiceBase logs the details)
                throw new InvalidOperationException(oauthResult.ErrorMessage ?? $"{provider} sign-in could not be completed. Please try again.");
            }

            return (oauthResult.AccessToken!, oauthResult.RefreshToken!);
        }

        /// <summary>
        /// Link OAuth account for any provider
        /// </summary>
        public async Task<bool> LinkOAuthAccountAsync(OAuthProvider provider, Guid userId, string code, string redirectUri)
        {
            var oauthService = _oauthServiceFactory.GetService(provider);
            return await oauthService.LinkAccountAsync(userId, code, redirectUri);
        }

        #endregion
    }
}