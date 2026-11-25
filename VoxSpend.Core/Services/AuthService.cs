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
            // Consumes the old token and issues a replacement (rotation)
            var rotated = await _refreshTokenService.RotateAsync(refreshToken);
            if (rotated == null)
            {
                throw new UnauthorizedAccessException("Invalid or expired refresh token");
            }

            var (userId, newRefreshToken) = rotated.Value;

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

        public async Task<bool> VerifyEmailAsync(string email, string token)
        {
            // Find the user with the given email
            var user = await _userService.GetUserByEmailAsync(email);

            if (user == null)
            {
                throw new ArgumentException("User not found");
            }
            // Email verification tokens are not issued yet (no endpoint or email is sent at registration),
            // so no token can be valid. Previously any token marked the email as verified.
            // To finish the feature: issue a hashed, expiring token at registration, email the link,
            // validate it here, and expose a verify-email endpoint.
            _ = token;
            return false;
        }

        #endregion

        #region Password Management (Delegated to PasswordService)

        public async Task<bool> ChangePasswordAsync(Guid userId, string currentPassword, string newPassword)
        {
            var changed = await _passwordService.ChangePasswordAsync(userId, currentPassword, newPassword);
            if (changed)
            {
                // Sign out every other session once the password changes
                await _refreshTokenService.RevokeAllForUserAsync(userId);
            }

            return changed;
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

        #region OAuth Authentication (Delegated to OAuth Services)

        public async Task<string> GetGoogleAuthUrlAsync(string redirectUri)
        {
            var googleService = _oauthServiceFactory.GetService(OAuthProvider.Google);
            return await googleService.GetAuthUrlAsync(redirectUri);
        }

        public async Task<(string Token, string RefreshToken)> AuthenticateGoogleUserAsync(string code, string redirectUri)
        {
            var googleService = _oauthServiceFactory.GetService(OAuthProvider.Google);
            var oauthResult = await googleService.HandleCallbackAsync(code, redirectUri);

            if (!oauthResult.Success)
            {
                throw new InvalidOperationException($"Google authentication failed: {oauthResult.ErrorMessage}");
            }

            // OAuth service already handled user creation/linking and token generation
            return (oauthResult.AccessToken!, oauthResult.RefreshToken!);
        }

        public async Task<bool> LinkGoogleAccountAsync(Guid userId, string code, string redirectUri)
        {
            var googleService = _oauthServiceFactory.GetService(OAuthProvider.Google);
            return await googleService.LinkAccountAsync(userId, code, redirectUri);
        }

        #endregion

        #region Generic OAuth Methods (Future-proofed)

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
                throw new InvalidOperationException($"{provider} authentication failed: {oauthResult.ErrorMessage}");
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

        /// <summary>
        /// Get all available OAuth providers
        /// </summary>
        public IEnumerable<OAuthProvider> GetAvailableOAuthProviders()
        {
            return _oauthServiceFactory.GetAvailableServices().Select(s => s.Provider);
        }

        #endregion
    }
}