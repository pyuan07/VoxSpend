using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.RateLimiting;
using Npgsql;
using System.Security.Claims;
using VoxSpend.Core.Constants;
using VoxSpend.Core.DTOs;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Services;
using VoxSpend.WebApi.Infrastructure;
using VoxSpend.WebApi.Models.Common;
using VoxSpend.WebApi.Models.Requests;
using VoxSpend.WebApi.Models.Responses;

namespace VoxSpend.WebApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : BaseAuthController
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService, IUriValidationService uriValidationService)
            : base(uriValidationService)
        {
            _authService = authService ?? throw new ArgumentNullException(nameof(authService));
        }

        /// <summary>
        /// Register a new user
        /// </summary>
        [HttpPost("register")]
        [AllowAnonymous]
        [EnableRateLimiting("RegisterPolicy")]
        public async Task<IActionResult> Register([FromBody] RegisterUserDto registerUserDto)
        {
            if (registerUserDto.Password != registerUserDto.ConfirmPassword)
            {
                return BadRequest(ApiResponse.IsError("Passwords do not match"));
            }

            try
            {
                var result = await _authService.RegisterUserAsync(registerUserDto);
                return Ok(ApiResponse.IsSuccess("User Registered Successfully!"));
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException pgEx && pgEx.SqlState == "23505")
            {
                // Handle duplicate key constraint violation (likely from timeout/retry scenario)
                if (pgEx.ConstraintName == "PK_Users")
                {
                    return Conflict(ApiResponse.IsError("User registration is already in progress or user already exists"));
                }
                else if (pgEx.TableName == "Users")
                {
                    // Could be email or username unique constraint
                    return Conflict(ApiResponse.IsError("Email or username is already taken"));
                }
                throw; // Re-throw if it's a different constraint
            }
        }
        
        /// <summary>
        /// Login a user
        /// </summary>
        [HttpPost("login")]
        [AllowAnonymous]
        [EnableRateLimiting("AuthPolicy")]
        public async Task<IActionResult> Login([FromBody] LoginRequest loginRequest)
        {
            var (token, refreshToken) = await _authService.AuthenticateAsync(loginRequest.Email, loginRequest.Password);
            
            // Set refresh token as HTTP-only cookie
            SetRefreshTokenCookie(refreshToken);
                
            var authResponse = new AuthResponse
            {
                Token = token,
                // Don't send refresh token in response body anymore
                RefreshToken = null
            };
                
            return Ok(ApiResponse<AuthResponse>.IsSuccess(authResponse, "Login Successfully!"));
        }

        [HttpPost("reset-password")]
        [AllowAnonymous]
        [EnableRateLimiting("PasswordResetPolicy")]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest resetPasswordRequest)
        {
            if (resetPasswordRequest.NewPassword != resetPasswordRequest.ConfirmPassword)
            {
                return BadRequest(ApiResponse.IsError("Passwords do not match"));
            }

            var result = await _authService.ResetPasswordAsync(resetPasswordRequest.Token, resetPasswordRequest.NewPassword);
            if (result)
            {
                return Ok(ApiResponse.IsSuccess("Password Reset Successfully!"));
            }
            return BadRequest(ApiResponse.IsError("Invalid or expired token"));
        }

        //change password
        [HttpPost("change-password")]
        [Authorize]
        [EnableRateLimiting("AuthPolicy")]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest changePasswordRequest)
        {
            if (changePasswordRequest.NewPassword != changePasswordRequest.ConfirmPassword)
            {
                return BadRequest(ApiResponse.IsError("Passwords do not match"));
            }
            if (!TryGetCurrentUserId(out var userId))
            {
                return Unauthorized(ApiResponse.IsError("User is not authenticated"));
            }
            var result = await _authService.ChangePasswordAsync(userId, changePasswordRequest.CurrentPassword, changePasswordRequest.NewPassword);
            if (result)
            {
                return Ok(ApiResponse.IsSuccess("Password Changed Successfully!"));
            }
            return BadRequest(ApiResponse.IsError("Password Change Failed!"));
        }

        /// <summary>
        /// Request a password reset token
        /// </summary>
        [HttpPost("forgot-password")]
        [AllowAnonymous]
        [EnableRateLimiting("PasswordResetPolicy")]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request)
        {
            await _authService.ForgotPasswordAsync(request.Email);
            
            // Always return success for security reasons (even if email doesn't exist)
            return Ok(ApiResponse.IsSuccess("If your email exists in our system, you will receive a password reset link shortly"));
        }

        /// <summary>
        /// Refresh authentication token
        /// </summary>
        [HttpPost("refresh-token")]
        [RequireClientHeader]
        [AllowAnonymous]
        [EnableRateLimiting("AuthPolicy")]
        public async Task<IActionResult> RefreshToken()
        {
            try
            {
                // Get refresh token from HTTP-only cookie
                if (!Request.Cookies.TryGetValue(SecurityConstants.Cookies.RefreshToken, out var refreshToken) || string.IsNullOrEmpty(refreshToken))
                {
                    return Unauthorized(ApiResponse.IsError("Refresh token not found"));
                }

                var (newToken, newRefreshToken) = await _authService.RefreshTokenAsync(refreshToken);
                
                // Set new refresh token as HTTP-only cookie
                SetRefreshTokenCookie(newRefreshToken);

                var authResponse = new AuthResponse
                {
                    Token = newToken,
                    // Don't send refresh token in response body
                    RefreshToken = null
                };

                return Ok(ApiResponse<AuthResponse>.IsSuccess(authResponse, "Token refreshed successfully"));
            }
            catch (UnauthorizedAccessException)
            {
                // Only a rejected token clears the cookie. Other failures (e.g. the database being
                // briefly unavailable) fall through to the exception middleware as a 500, so a
                // transient outage doesn't sign the user out.
                ClearRefreshTokenCookie();
                return Unauthorized(ApiResponse.IsError("Invalid or expired refresh token"));
            }
        }

        /// <summary>
        /// Validate token (for testing purposes)
        /// </summary>
        [HttpGet("validate-token")]
        [Authorize]
        public IActionResult ValidateToken()
        {
            return Ok(ApiResponse.IsSuccess("Token Valid"));
        }

        /// <summary>
        /// Get Google OAuth URL for login/signup
        /// </summary>
        [HttpGet("google/url")]
        [AllowAnonymous]
        public Task<IActionResult> GetGoogleUrl([FromQuery] string redirectUri, [FromQuery] string? state)
            => GetOAuthUrlAsync(Core.Models.OAuth.OAuthProvider.Google, "Google", redirectUri, state);

        /// <summary>
        /// Handle Google OAuth callback for login/signup
        /// </summary>
        [HttpPost("google/callback")]
        [AllowAnonymous]
        [EnableRateLimiting("AuthPolicy")]
        public async Task<IActionResult> GoogleCallback([FromBody] OAuthCallbackRequest request)
        {
            var redirectError = ValidateRedirectUri(request.RedirectUri, "Google");
            if (redirectError != null) return redirectError;

            return await HandleOAuthCallback<AuthResponse>(
                () => _authService.AuthenticateOAuthUserAsync(Core.Models.OAuth.OAuthProvider.Google, request.Code, request.RedirectUri),
                "Google");
        }

        /// <summary>
        /// Logout user and clear refresh token cookie
        /// </summary>
        [HttpPost("logout")]
        [RequireClientHeader]
        [AllowAnonymous] // Revocation only needs the refresh cookie; must work after the access token expires
        public async Task<IActionResult> Logout()
        {
            // Revoke the session server-side, then clear the cookie
            Request.Cookies.TryGetValue(SecurityConstants.Cookies.RefreshToken, out var refreshToken);
            await _authService.LogoutAsync(refreshToken);
            ClearRefreshTokenCookie();
            
            return Ok(ApiResponse.IsSuccess("Logged out successfully"));
        }

        /// <summary>
        /// Link an existing account with Google
        /// </summary>
        [HttpPost("google/link")]
        [Authorize]
        [EnableRateLimiting("AuthPolicy")]
        public Task<IActionResult> LinkGoogleAccount([FromBody] OAuthCallbackRequest request)
            => LinkOAuthAccountAsync(Core.Models.OAuth.OAuthProvider.Google, "Google", request);

        /// <summary>
        /// Get Microsoft OAuth URL for login/signup
        /// </summary>
        [HttpGet("microsoft/url")]
        [AllowAnonymous]
        public Task<IActionResult> GetMicrosoftUrl([FromQuery] string redirectUri, [FromQuery] string? state)
            => GetOAuthUrlAsync(Core.Models.OAuth.OAuthProvider.Microsoft, "Microsoft", redirectUri, state);

        /// <summary>
        /// Handle Microsoft OAuth callback for login/signup
        /// </summary>
        [HttpPost("microsoft/callback")]
        [AllowAnonymous]
        [EnableRateLimiting("AuthPolicy")]
        public async Task<IActionResult> MicrosoftCallback([FromBody] OAuthCallbackRequest request)
        {
            var redirectError = ValidateRedirectUri(request.RedirectUri, "Microsoft");
            if (redirectError != null) return redirectError;

            return await HandleOAuthCallback<AuthResponse>(
                () => _authService.AuthenticateOAuthUserAsync(Core.Models.OAuth.OAuthProvider.Microsoft, request.Code, request.RedirectUri),
                "Microsoft");
        }

        /// <summary>
        /// Link an existing account with Microsoft
        /// </summary>
        [HttpPost("microsoft/link")]
        [Authorize]
        [EnableRateLimiting("AuthPolicy")]
        public Task<IActionResult> LinkMicrosoftAccount([FromBody] OAuthCallbackRequest request)
            => LinkOAuthAccountAsync(Core.Models.OAuth.OAuthProvider.Microsoft, "Microsoft", request);

        private bool TryGetCurrentUserId(out Guid userId)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return Guid.TryParse(userIdClaim, out userId);
        }

        private async Task<IActionResult> GetOAuthUrlAsync(
            Core.Models.OAuth.OAuthProvider provider,
            string providerName,
            string redirectUri,
            string? state)
        {
            var redirectError = ValidateRedirectUri(redirectUri, providerName) ?? ValidateOAuthState(state);
            if (redirectError != null) return redirectError;

            try
            {
                var url = await _authService.GetOAuthUrlAsync(provider, redirectUri, state!);
                return Ok(ApiResponse<string>.IsSuccess(url, $"{providerName} OAuth URL generated successfully"));
            }
            catch (NotSupportedException ex)
            {
                return BadRequest(ApiResponse.IsError($"{providerName} OAuth is not supported: {ex.Message}"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.IsError($"{providerName} OAuth configuration error: {ex.Message}"));
            }
        }

        private async Task<IActionResult> LinkOAuthAccountAsync(
            Core.Models.OAuth.OAuthProvider provider,
            string providerName,
            OAuthCallbackRequest request)
        {
            var redirectError = ValidateRedirectUri(request.RedirectUri, providerName);
            if (redirectError != null) return redirectError;

            if (!TryGetCurrentUserId(out var userId))
            {
                return Unauthorized(ApiResponse.IsError("User is not authenticated"));
            }

            try
            {
                var result = await _authService.LinkOAuthAccountAsync(provider, userId, request.Code, request.RedirectUri);

                if (result)
                {
                    return Ok(ApiResponse.IsSuccess($"{providerName} account linked successfully"));
                }

                return BadRequest(ApiResponse.IsError($"Failed to link {providerName} account"));
            }
            catch (NotSupportedException ex)
            {
                return BadRequest(ApiResponse.IsError($"{providerName} OAuth is not supported: {ex.Message}"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.IsError(ex.Message));
            }
        }
    }
} 