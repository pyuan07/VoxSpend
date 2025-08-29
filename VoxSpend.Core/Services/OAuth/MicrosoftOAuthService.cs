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
    private readonly ICacheService _cacheService;

    public OAuthProvider Provider => OAuthProvider.Microsoft;

    public MicrosoftOAuthService(
        IConfiguration configuration,
        IHttpClientFactory httpClientFactory,
        IUserService userService,
        ITokenService tokenService,
        ICacheService cacheService)
    {
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _httpClientFactory = httpClientFactory ?? throw new ArgumentNullException(nameof(httpClientFactory));
        _userService = userService ?? throw new ArgumentNullException(nameof(userService));
        _tokenService = tokenService ?? throw new ArgumentNullException(nameof(tokenService));
        _cacheService = cacheService ?? throw new ArgumentNullException(nameof(cacheService));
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

            // Find or create user
            var user = await _userService.GetUserByEmailAsync(oauthUserInfo.Email);
            var isNewUser = user == null;

            if (user == null)
            {
                // Auto-detect currency from Microsoft user's locale or country
                var defaultCurrency = GetCurrencyFromLocale(oauthUserInfo.Locale) ?? 
                                    GetCurrencyFromCountry(microsoftUserInfo.Country);

                await _userService.CreateUserAsync(
                    oauthUserInfo.Email,
                    oauthUserInfo.Name ?? string.Empty,
                    CreateRandomPassword(), // Random password - user won't use it
                    defaultCurrency);

                user = await _userService.GetUserByEmailAsync(oauthUserInfo.Email);
                if (user == null)
                {
                    return new OAuthResult
                    {
                        Success = false,
                        ErrorMessage = "Failed to create user account"
                    };
                }

                // Mark user as email verified since Microsoft already verified it
                user.IsEmailVerified = true;
                user.ExternalId = oauthUserInfo.Id;
                user.ExternalProvider = "Microsoft";
                await _userService.UpdateUser(user);
            }
            else if (string.IsNullOrEmpty(user.ExternalId))
            {
                // Link existing account with Microsoft
                user.ExternalId = oauthUserInfo.Id;
                user.ExternalProvider = "Microsoft";
                user.IsEmailVerified = true;
                await _userService.UpdateUser(user);
            }

            // Update last login
            user.LastLogin = DateTimeOffset.UtcNow;
            await _userService.UpdateUser(user);

            // Generate tokens
            var token = _tokenService.GenerateJwtToken(user);
            var refreshToken = _tokenService.GenerateRefreshToken();

            // Store refresh token in cache (24 hours expiry)
            _cacheService.Set($"refresh_{refreshToken}", user.Id.ToString(), TimeSpan.FromHours(24));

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
        
        // If email isn't verified, mark it as verified now
        if (!user.IsEmailVerified)
        {
            user.IsEmailVerified = true;
        }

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
            
            if (userInfo == null || string.IsNullOrEmpty(userInfo.Mail))
            {
                throw new InvalidOperationException("Invalid Microsoft user info received");
            }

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
            Email = microsoftUser.Mail ?? microsoftUser.UserPrincipalName,
            Name = microsoftUser.DisplayName,
            FirstName = microsoftUser.GivenName,
            LastName = microsoftUser.Surname,
            PictureUrl = null, // Microsoft Graph requires additional call for profile photo
            Locale = microsoftUser.PreferredLanguage,
            EmailVerified = true, // Microsoft always verifies emails
            Provider = OAuthProvider.Microsoft
        };
    }

    private static string CreateRandomPassword()
    {
        return Guid.NewGuid().ToString() + Guid.NewGuid().ToString();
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