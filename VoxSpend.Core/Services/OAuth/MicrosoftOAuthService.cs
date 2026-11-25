using Microsoft.Extensions.Configuration;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Models.OAuth;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;

namespace VoxSpend.Core.Services.OAuth;

/// <summary>
/// Microsoft OAuth service implementation
/// </summary>
public class MicrosoftOAuthService : IOAuthService
{
    private readonly IConfiguration _configuration;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IUserService _userService;
    private readonly ITokenService _tokenService;
    private readonly IRefreshTokenService _refreshTokenService;

    public OAuthProvider Provider => OAuthProvider.Microsoft;

    public MicrosoftOAuthService(
        IConfiguration configuration,
        IHttpClientFactory httpClientFactory,
        IUserService userService,
        ITokenService tokenService,
        IRefreshTokenService refreshTokenService)
    {
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _httpClientFactory = httpClientFactory ?? throw new ArgumentNullException(nameof(httpClientFactory));
        _userService = userService ?? throw new ArgumentNullException(nameof(userService));
        _tokenService = tokenService ?? throw new ArgumentNullException(nameof(tokenService));
        _refreshTokenService = refreshTokenService ?? throw new ArgumentNullException(nameof(refreshTokenService));
    }

    public async Task<string> GetAuthUrlAsync(string redirectUri, string? state = null)
    {
        var clientId = _configuration["Authentication:Microsoft:ClientId"];
        
        if (string.IsNullOrEmpty(clientId))
        {
            throw new InvalidOperationException("Microsoft OAuth Client ID is not configured");
        }

        if (string.IsNullOrEmpty(redirectUri))
        {
            throw new ArgumentException("Redirect URI cannot be null or empty", nameof(redirectUri));
        }

        // Validate redirect URI format
        if (!Uri.TryCreate(redirectUri, UriKind.Absolute, out var uri))
        {
            throw new ArgumentException("Invalid redirect URI format", nameof(redirectUri));
        }

        // Microsoft OAuth 2.0 authorization endpoint
        var authUrl = "https://login.microsoftonline.com/common/oauth2/v2.0/authorize";
        var scope = "openid profile email User.Read"; // Microsoft Graph scopes

        var queryParams = new Dictionary<string, string>
        {
            { "client_id", clientId },
            { "redirect_uri", redirectUri },
            { "response_type", "code" },
            { "scope", scope },
            { "response_mode", "query" }
        };

        if (!string.IsNullOrEmpty(state))
        {
            queryParams.Add("state", state);
        }

        var queryString = string.Join("&", queryParams.Select(kvp => $"{kvp.Key}={Uri.EscapeDataString(kvp.Value)}"));
        return $"{authUrl}?{queryString}";
    }

    public async Task<OAuthResult> HandleCallbackAsync(string code, string redirectUri, string? state = null)
    {
        try
        {
            // Get user info from Microsoft
            var microsoftUserInfo = await GetMicrosoftUserInfoInternalAsync(code, redirectUri);
            var oauthUserInfo = MapMicrosoftUserToOAuthUser(microsoftUserInfo);

            var (user, isNewUser) = await new OAuthAccountResolver(_userService, _refreshTokenService)
                .ResolveAsync(oauthUserInfo, "Microsoft", GetCurrencyFromLocale(oauthUserInfo.Locale) ?? GetCurrencyFromCountry(microsoftUserInfo.Country));

            // Update last login
            user.LastLogin = DateTimeOffset.UtcNow;
            await _userService.UpdateUser(user);

            // Generate tokens
            var token = _tokenService.GenerateJwtToken(user);
            var refreshToken = await _refreshTokenService.IssueAsync(user.Id);

            return new OAuthResult
            {
                Success = true,
                UserInfo = oauthUserInfo,
                AccessToken = token,
                RefreshToken = refreshToken,
                IsNewUser = isNewUser
            };
        }
        catch (Exception ex)
        {
            return new OAuthResult
            {
                Success = false,
                ErrorMessage = ex.Message
            };
        }
    }

    public async Task<OAuthUserInfo> GetUserInfoAsync(string code, string redirectUri)
    {
        var microsoftUserInfo = await GetMicrosoftUserInfoInternalAsync(code, redirectUri);
        return MapMicrosoftUserToOAuthUser(microsoftUserInfo);
    }

    public async Task<bool> LinkAccountAsync(Guid userId, string code, string redirectUri)
    {
        var user = await _userService.GetUserByIdAsync(userId);
        if (user == null)
        {
            throw new ArgumentException("User not found");
        }

        // Get Microsoft user info
        var microsoftUserInfo = await GetMicrosoftUserInfoInternalAsync(code, redirectUri);
        var oauthUserInfo = MapMicrosoftUserToOAuthUser(microsoftUserInfo);

        // Check if another account is already linked to this Microsoft account
        var existingUser = await _userService.GetUserByExternalIdAsync(oauthUserInfo.Id, "Microsoft");
        if (existingUser != null && existingUser.Id != userId)
        {
            throw new InvalidOperationException("This Microsoft account is already linked to another user");
        }

        // Link the Microsoft account
        user.ExternalId = oauthUserInfo.Id;
        user.ExternalProvider = "Microsoft";

        await _userService.UpdateUser(user);
        return true;
    }

    public async Task<bool> IsAvailableAsync()
    {
        var clientId = _configuration["Authentication:Microsoft:ClientId"];
        var clientSecret = _configuration["Authentication:Microsoft:ClientSecret"];
        
        return !string.IsNullOrEmpty(clientId) && !string.IsNullOrEmpty(clientSecret);
    }

    #region Private Methods

    private async Task<MicrosoftUserInfo> GetMicrosoftUserInfoInternalAsync(string code, string redirectUri)
    {
        var clientId = _configuration["Authentication:Microsoft:ClientId"];
        var clientSecret = _configuration["Authentication:Microsoft:ClientSecret"];

        if (string.IsNullOrEmpty(clientId) || string.IsNullOrEmpty(clientSecret))
        {
            throw new InvalidOperationException("Microsoft OAuth credentials are not configured properly");
        }

        try
        {
            // Step 1: Exchange authorization code for tokens
            var tokenEndpoint = "https://login.microsoftonline.com/common/oauth2/v2.0/token";

            using var httpClient = _httpClientFactory.CreateClient();
            
            var tokenRequest = new Dictionary<string, string>
            {
                { "client_id", clientId },
                { "client_secret", clientSecret },
                { "code", code },
                { "redirect_uri", redirectUri },
                { "grant_type", "authorization_code" }
            };

            var tokenResponse = await httpClient.PostAsync(
                tokenEndpoint,
                new FormUrlEncodedContent(tokenRequest)
            );

            if (!tokenResponse.IsSuccessStatusCode)
            {
                var errorContent = await tokenResponse.Content.ReadAsStringAsync();
                throw new InvalidOperationException($"Failed to exchange Microsoft authorization code: {tokenResponse.StatusCode} - {errorContent}");
            }

            var tokenContent = await tokenResponse.Content.ReadFromJsonAsync<JsonElement>();
            
            if (!tokenContent.TryGetProperty("access_token", out var accessTokenProperty))
            {
                throw new InvalidOperationException("Microsoft token response missing access_token");
            }

            var accessToken = accessTokenProperty.GetString();
            if (string.IsNullOrEmpty(accessToken))
            {
                throw new InvalidOperationException("Microsoft access token is empty");
            }

            // The ID token came straight from Microsoft's token endpoint over TLS, so its claims can be read
            // without re-validating the signature (OIDC Core 3.1.3.7). tid tells us whether this is a
            // personal account, the only kind whose email Microsoft has verified.
            string? tenantId = null, idTokenEmail = null;
            if (tokenContent.TryGetProperty("id_token", out var idTokenProperty) && idTokenProperty.GetString() is { Length: > 0 } idToken)
            {
                var claims = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler().ReadJwtToken(idToken).Claims.ToList();
                tenantId = claims.FirstOrDefault(c => c.Type == "tid")?.Value;
                idTokenEmail = claims.FirstOrDefault(c => c.Type == "email")?.Value;
            }

            // Step 2: Get user information with the access token using Microsoft Graph API
            var userInfoEndpoint = "https://graph.microsoft.com/v1.0/me";
            
            httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);
            
            var userInfoResponse = await httpClient.GetAsync(userInfoEndpoint);

            if (!userInfoResponse.IsSuccessStatusCode)
            {
                var errorContent = await userInfoResponse.Content.ReadAsStringAsync();
                throw new InvalidOperationException($"Failed to get Microsoft user info: {userInfoResponse.StatusCode} - {errorContent}");
            }

            var userInfo = await userInfoResponse.Content.ReadFromJsonAsync<MicrosoftUserInfo>();
            
            if (userInfo == null || string.IsNullOrEmpty(userInfo.Id))
            {
                throw new InvalidOperationException("Invalid Microsoft user info received");
            }

            userInfo.TenantId = tenantId;
            userInfo.IdTokenEmail = idTokenEmail;

            return userInfo;
        }
        catch (HttpRequestException ex)
        {
            throw new InvalidOperationException($"Network error while communicating with Microsoft: {ex.Message}", ex);
        }
        catch (TaskCanceledException ex)
        {
            throw new InvalidOperationException($"Timeout while communicating with Microsoft: {ex.Message}", ex);
        }
    }

    private static OAuthUserInfo MapMicrosoftUserToOAuthUser(MicrosoftUserInfo microsoftUser)
    {
        return new OAuthUserInfo
        {
            Id = microsoftUser.Id,
            Email = microsoftUser.VerifiedEmail ?? microsoftUser.Mail ?? microsoftUser.UserPrincipalName,
            Name = microsoftUser.DisplayName,
            FirstName = microsoftUser.GivenName,
            LastName = microsoftUser.Surname,
            PictureUrl = null, // Microsoft Graph requires additional call for profile photo
            Locale = microsoftUser.PreferredLanguage,
            // Work/school accounts: mail and UPN are set by the tenant admin and prove nothing
            EmailVerified = microsoftUser.VerifiedEmail != null,
            Provider = OAuthProvider.Microsoft
        };
    }

    #endregion

    #region Currency Utilities (Shared with Google)

    /// <summary>
    /// Gets currency code from user's locale
    /// </summary>
    private static CurrencyCode? GetCurrencyFromLocale(string? locale)
    {
        if (string.IsNullOrEmpty(locale))
            return null;

        // Use same logic as GoogleOAuthService
        return GoogleOAuthService.GetCurrencyFromLocale(locale);
    }

    /// <summary>
    /// Gets currency code from country code
    /// </summary>
    private static CurrencyCode GetCurrencyFromCountry(string? countryCode)
    {
        if (string.IsNullOrEmpty(countryCode))
            return CurrencyCode.USD;

        // Use same logic as GoogleOAuthService  
        return GoogleOAuthService.GetCurrencyFromCountry(countryCode);
    }

    #endregion
}

/// <summary>
/// Microsoft user information model (Microsoft Graph API response)
/// </summary>
public class MicrosoftUserInfo
{
    /// <summary>Tenant id of personal Microsoft accounts (outlook.com, hotmail.com, live.com).</summary>
    public const string PersonalAccountsTenantId = "9188040d-6c67-4c5b-b112-36a304b66dad";

    /// <summary>From the ID token's "tid" claim.</summary>
    [JsonIgnore]
    public string? TenantId { get; set; }

    /// <summary>From the ID token's "email" claim.</summary>
    [JsonIgnore]
    public string? IdTokenEmail { get; set; }

    /// <summary>
    /// The email, only when Microsoft has verified it: personal accounts. Null for work/school accounts.
    /// </summary>
    [JsonIgnore]
    public string? VerifiedEmail =>
        string.Equals(TenantId, PersonalAccountsTenantId, StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(IdTokenEmail)
            ? IdTokenEmail
            : null;

    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;
    
    [JsonPropertyName("mail")]
    public string? Mail { get; set; }
    
    [JsonPropertyName("userPrincipalName")]
    public string UserPrincipalName { get; set; } = string.Empty;
    
    [JsonPropertyName("displayName")]
    public string DisplayName { get; set; } = string.Empty;
    
    [JsonPropertyName("givenName")]
    public string? GivenName { get; set; }
    
    [JsonPropertyName("surname")]
    public string? Surname { get; set; }
    
    [JsonPropertyName("preferredLanguage")]
    public string? PreferredLanguage { get; set; }
    
    [JsonPropertyName("country")]
    public string? Country { get; set; }
    
    [JsonPropertyName("jobTitle")]
    public string? JobTitle { get; set; }
    
    [JsonPropertyName("officeLocation")]
    public string? OfficeLocation { get; set; }
}