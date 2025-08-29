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
        private readonly ICacheService _cacheService;

        public AuthService(
            IUserService userService, 
            ITokenService tokenService,
            IPasswordService passwordService,
            IOAuthServiceFactory oauthServiceFactory,
            ICacheService cacheService)
        {
            _userService = userService ?? throw new ArgumentNullException(nameof(userService));
            _tokenService = tokenService ?? throw new ArgumentNullException(nameof(tokenService));
            _passwordService = passwordService ?? throw new ArgumentNullException(nameof(passwordService));
            _oauthServiceFactory = oauthServiceFactory ?? throw new ArgumentNullException(nameof(oauthServiceFactory));
            _cacheService = cacheService ?? throw new ArgumentNullException(nameof(cacheService));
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

            // Update last login
            user.LastLogin = DateTimeOffset.UtcNow;
            await _userService.UpdateUser(user);

            // Generate tokens
            var token = _tokenService.GenerateJwtToken(user);
            var refreshToken = _tokenService.GenerateRefreshToken();

            // Store refresh token in cache (24 hours expiry)
            _cacheService.Set($"refresh_{refreshToken}", user.Id.ToString(), TimeSpan.FromHours(24));

            return (token, refreshToken);
        }

        public string? GetUserIdFromToken(string token)
        {
            return _tokenService.GetUserIdFromToken(token);
        }

        public async Task<(string Token, string RefreshToken)> RefreshTokenAsync(string refreshToken)
        {
            // Check if refresh token exists in cache
            if (!_cacheService.TryGetValue($"refresh_{refreshToken}", out string? cachedUserId) || 
                string.IsNullOrEmpty(cachedUserId))
            {
                throw new UnauthorizedAccessException("Invalid or expired refresh token");
            }

            // Parse user ID
            if (!Guid.TryParse(cachedUserId, out var userId))
            {
                throw new UnauthorizedAccessException("Invalid refresh token data");
            }

            var user = await _userService.GetUserByIdAsync(userId);
            if (user == null)
            {
                throw new UnauthorizedAccessException("User not found");
            }

            // Generate new tokens
            var newToken = _tokenService.GenerateJwtToken(user);
            var newRefreshToken = _tokenService.GenerateRefreshToken();

            // Remove old refresh token from cache
            _cacheService.Remove($"refresh_{refreshToken}");

            // Store new refresh token in cache (24 hours expiry)
            _cacheService.Set($"refresh_{newRefreshToken}", user.Id.ToString(), TimeSpan.FromHours(24));

            // Update last login
            user.LastLogin = DateTimeOffset.UtcNow;
            await _userService.UpdateUser(user);

            return (newToken, newRefreshToken);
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
            //TODO: Verify the token and expiration time
            user.IsEmailVerified = true;
            await _userService.UpdateUser(user);

            return true;
        }

        #endregion

        #region Password Management (Delegated to PasswordService)

        public async Task<bool> ChangePasswordAsync(Guid userId, string currentPassword, string newPassword)
        {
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
        public async Task<string> GetOAuthUrlAsync(OAuthProvider provider, string redirectUri)
        {
            var oauthService = _oauthServiceFactory.GetService(provider);
            return await oauthService.GetAuthUrlAsync(redirectUri);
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