using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Text.RegularExpressions;
using VoxSpend.Core.Configuration;
using VoxSpend.Core.Services;
using VoxSpend.Core.Constants;
using VoxSpend.WebApi.Models.Common;
using VoxSpend.WebApi.Models.Responses;

namespace VoxSpend.WebApi.Controllers
{
    /// <summary>
    /// Base controller providing common authentication functionality
    /// </summary>
    [ApiController]
    public abstract class BaseAuthController : ControllerBase
    {
        private readonly IUriValidationService _uriValidationService;

        protected BaseAuthController(IUriValidationService uriValidationService)
        {
            _uriValidationService = uriValidationService ?? throw new ArgumentNullException(nameof(uriValidationService));
        }

        /// <summary>
        /// Validates OAuth redirect URI and returns BadRequest if invalid
        /// </summary>
        protected IActionResult? ValidateRedirectUri(string redirectUri, string provider)
        {
            if (!_uriValidationService.IsValidRedirectUri(redirectUri, provider))
            {
                return BadRequest(ApiResponse.IsError("Invalid or unauthorized redirect URI"));
            }
            return null;
        }

        private static readonly Regex OAuthStatePattern =
            new(@"^[A-Za-z0-9._~-]{16,128}$", RegexOptions.Compiled, TimeSpan.FromMilliseconds(100));

        /// <summary>
        /// Requires an OAuth "state" value (login-CSRF protection). The SPA generates it, keeps it in
        /// sessionStorage and rejects a callback whose state doesn't match, so an attacker cannot
        /// complete a sign-in into their own account in the victim's browser.
        /// </summary>
        protected IActionResult? ValidateOAuthState(string? state)
        {
            if (string.IsNullOrEmpty(state) || !OAuthStatePattern.IsMatch(state))
            {
                return BadRequest(ApiResponse.IsError("A valid OAuth state parameter is required"));
            }
            return null;
        }

        /// <summary>
        /// Gets the authenticated user ID from JWT claims
        /// </summary>
        protected IActionResult? GetAuthenticatedUserId(out Guid userId)
        {
            userId = Guid.Empty;
            
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out userId))
            {
                return Unauthorized(ApiResponse.IsError("User is not authenticated"));
            }
            
            return null;
        }

        /// <summary>
        /// SameSite for the refresh cookie. Strict works on localhost; Lax works when /api is proxied through the
        /// frontend's domain via the Cloudflare Worker; None is used when the SPA calls the API across origins.
        /// Defaults to Strict in Development, Lax when <c>Proxy:SharedSecret</c> is configured (first-party proxy),
        /// and None otherwise. Override with Auth:RefreshCookieSameSite (Strict | Lax | None).
        /// </summary>
        private SameSiteMode RefreshCookieSameSite
        {
            get
            {
                var services = HttpContext?.RequestServices;
                var config = services?.GetService<IConfiguration>();
                var configured = config?["Auth:RefreshCookieSameSite"];
                if (Enum.TryParse<SameSiteMode>(configured, ignoreCase: true, out var mode) && mode != SameSiteMode.Unspecified)
                    return mode;

                var isDevelopment = services?.GetService<IWebHostEnvironment>()?.IsDevelopment() ?? false;
                if (isDevelopment)
                    return SameSiteMode.Strict;

                var proxySecret = config?["Proxy:SharedSecret"];
                return ConfigurationPlaceholder.IsUsable(proxySecret) ? SameSiteMode.Lax : SameSiteMode.None;
            }
        }

        private int RefreshTokenExpiryDays
        {
            get
            {
                var configured = HttpContext?.RequestServices?.GetService<IConfiguration>()
                    ?.GetValue<int?>("JwtSettings:RefreshTokenExpirationDays");
                return configured is >= 1 ? configured.Value : SecurityConstants.Cookies.RefreshTokenExpiryDays;
            }
        }

        /// <summary>
        /// Sets refresh token as HTTP-only cookie with security settings
        /// </summary>
        protected void SetRefreshTokenCookie(string refreshToken)
        {
            var cookieOptions = new CookieOptions
            {
                HttpOnly = true,
                Secure = true, // HTTPS only
                SameSite = RefreshCookieSameSite,
                Expires = DateTimeOffset.UtcNow.AddDays(RefreshTokenExpiryDays),
                Path = SecurityConstants.Cookies.AuthPath
            };
            
            Response.Cookies.Append(SecurityConstants.Cookies.RefreshToken, refreshToken, cookieOptions);
        }

        /// <summary>
        /// Clears refresh token cookie
        /// </summary>
        protected void ClearRefreshTokenCookie()
        {
            var cookieOptions = new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = RefreshCookieSameSite,
                Expires = DateTimeOffset.UtcNow.AddDays(-1), // Expire immediately
                Path = SecurityConstants.Cookies.AuthPath
            };
            
            Response.Cookies.Append(SecurityConstants.Cookies.RefreshToken, "", cookieOptions);
        }

        /// <summary>
        /// Handles OAuth authentication with common error handling
        /// </summary>
        protected async Task<IActionResult> HandleOAuthCallback<T>(
            Func<Task<(string Token, string RefreshToken)>> authCallback,
            string provider)
        {
            try
            {
                var (token, refreshToken) = await authCallback();
                
                SetRefreshTokenCookie(refreshToken);

                var authResponse = new AuthResponse
                {
                    Token = token,
                    RefreshToken = null // Don't send refresh token in response body
                };

                return Ok(ApiResponse<AuthResponse>.IsSuccess(authResponse, $"{provider} authentication successful"));
            }
            catch (NotSupportedException ex)
            {
                return BadRequest(ApiResponse.IsError($"{provider} OAuth is not supported: {ex.Message}"));
            }
            catch (InvalidOperationException ex)
            {
                // Already a user-facing message: OAuth services never put provider responses in it
                return BadRequest(ApiResponse.IsError(ex.Message));
            }
        }

        /// <summary>
        /// Validates password match with consistent error message
        /// </summary>
        protected IActionResult? ValidatePasswordMatch(string password, string confirmPassword)
        {
            if (password != confirmPassword)
            {
                return BadRequest(ApiResponse.IsError("Passwords do not match"));
            }
            return null;
        }
    }
}