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
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest changePasswordRequest)
        {
            if (changePasswordRequest.NewPassword != changePasswordRequest.ConfirmPassword)
            {
                return BadRequest(ApiResponse.IsError("Passwords do not match"));
            }
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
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
                if (!Request.Cookies.TryGetValue("refreshToken", out var refreshToken) || string.IsNullOrEmpty(refreshToken))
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
        public async Task<IActionResult> GetGoogleUrl([FromQuery] string redirectUri, [FromQuery] string? state)
        {
            var redirectError = ValidateRedirectUri(redirectUri, "Google") ?? ValidateOAuthState(state);
            if (redirectError != null) return redirectError;

            try
            {
                var url = await _authService.GetOAuthUrlAsync(Core.Models.OAuth.OAuthProvider.Google, redirectUri, state!);
                return Ok(ApiResponse<string>.IsSuccess(url, "Google OAuth URL generated successfully"));
            }
            catch (NotSupportedException ex)
            {
                return BadRequest(ApiResponse.IsError($"Google OAuth is not supported: {ex.Message}"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.IsError($"Google OAuth configuration error: {ex.Message}"));
            }
        }

        /// <summary>
        /// Handle Google OAuth callback for login/signup
        /// </summary>
        [HttpPost("google/callback")]
        [AllowAnonymous]
        [EnableRateLimiting("AuthPolicy")]
        public async Task<IActionResult> GoogleCallback([FromBody] GoogleCallbackRequest request)
        {
            var redirectError = ValidateRedirectUri(request.RedirectUri, "Google");
            if (redirectError != null) return redirectError;

            try
            {
                var (token, refreshToken) = await _authService.AuthenticateOAuthUserAsync(Core.Models.OAuth.OAuthProvider.Google, request.Code, request.RedirectUri);
                
                // Set refresh token as HTTP-only cookie
                SetRefreshTokenCookie(refreshToken);
                    
                var authResponse = new AuthResponse
                {
                    Token = token,
                    // Don't send refresh token in response body
                    RefreshToken = null
                };
                    
                return Ok(ApiResponse<AuthResponse>.IsSuccess(authResponse, "Google authentication successful"));
            }
            catch (NotSupportedException ex)
            {
                return BadRequest(ApiResponse.IsError($"Google OAuth is not supported: {ex.Message}"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.IsError($"Google OAuth error: {ex.Message}"));
            }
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
        public async Task<IActionResult> LinkGoogleAccount([FromBody] GoogleCallbackRequest request)
        {
            var redirectError = ValidateRedirectUri(request.RedirectUri, "Google");
            if (redirectError != null) return redirectError;

            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            {
                return Unauthorized(ApiResponse.IsError("User is not authenticated"));
            }

            try
            {
                var result = await _authService.LinkOAuthAccountAsync(Core.Models.OAuth.OAuthProvider.Google, userId, request.Code, request.RedirectUri);
                
                if (result)
                {
                    return Ok(ApiResponse.IsSuccess("Google account linked successfully"));
                }
                
                return BadRequest(ApiResponse.IsError("Failed to link Google account"));
            }
            catch (NotSupportedException ex)
            {
                return BadRequest(ApiResponse.IsError($"Google OAuth is not supported: {ex.Message}"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.IsError($"Google OAuth error: {ex.Message}"));
            }
        }

        /// <summary>
        /// Get Microsoft OAuth URL for login/signup
        /// </summary>
        [HttpGet("microsoft/url")]
        [AllowAnonymous]
        public async Task<IActionResult> GetMicrosoftUrl([FromQuery] string redirectUri, [FromQuery] string? state)
        {
            var redirectError = ValidateRedirectUri(redirectUri, "Microsoft") ?? ValidateOAuthState(state);
            if (redirectError != null) return redirectError;

            try
            {
                var url = await _authService.GetOAuthUrlAsync(Core.Models.OAuth.OAuthProvider.Microsoft, redirectUri, state!);
                return Ok(ApiResponse<string>.IsSuccess(url, "Microsoft OAuth URL generated successfully"));
            }
            catch (NotSupportedException ex)
            {
                return BadRequest(ApiResponse.IsError($"Microsoft OAuth is not supported: {ex.Message}"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.IsError($"Microsoft OAuth configuration error: {ex.Message}"));
            }
        }

        /// <summary>
        /// Handle Microsoft OAuth callback for login/signup
        /// </summary>
        [HttpPost("microsoft/callback")]
        [AllowAnonymous]
        [EnableRateLimiting("AuthPolicy")]
        public async Task<IActionResult> MicrosoftCallback([FromBody] MicrosoftCallbackRequest request)
        {
            var redirectError = ValidateRedirectUri(request.RedirectUri, "Microsoft");
            if (redirectError != null) return redirectError;

            try
            {
                var (token, refreshToken) = await _authService.AuthenticateOAuthUserAsync(Core.Models.OAuth.OAuthProvider.Microsoft, request.Code, request.RedirectUri);
                
                // Set refresh token as HTTP-only cookie
                SetRefreshTokenCookie(refreshToken);
                    
                var authResponse = new AuthResponse
                {
                    Token = token,
                    // Don't send refresh token in response body
                    RefreshToken = null
                };
                    
                return Ok(ApiResponse<AuthResponse>.IsSuccess(authResponse, "Microsoft authentication successful"));
            }
            catch (NotSupportedException ex)
            {
                return BadRequest(ApiResponse.IsError($"Microsoft OAuth is not supported: {ex.Message}"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.IsError($"Microsoft OAuth error: {ex.Message}"));
            }
        }

        /// <summary>
        /// Link an existing account with Microsoft
        /// </summary>
        [HttpPost("microsoft/link")]
        [Authorize]
        public async Task<IActionResult> LinkMicrosoftAccount([FromBody] MicrosoftCallbackRequest request)
        {
            var redirectError = ValidateRedirectUri(request.RedirectUri, "Microsoft");
            if (redirectError != null) return redirectError;

            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            {
                return Unauthorized(ApiResponse.IsError("User is not authenticated"));
            }

            try
            {
                var result = await _authService.LinkOAuthAccountAsync(Core.Models.OAuth.OAuthProvider.Microsoft, userId, request.Code, request.RedirectUri);
                
                if (result)
                {
                    return Ok(ApiResponse.IsSuccess("Microsoft account linked successfully"));
                }
                
                return BadRequest(ApiResponse.IsError("Failed to link Microsoft account"));
            }
            catch (NotSupportedException ex)
            {
                return BadRequest(ApiResponse.IsError($"Microsoft OAuth is not supported: {ex.Message}"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse.IsError($"Microsoft OAuth error: {ex.Message}"));
            }
        }


    }
} 