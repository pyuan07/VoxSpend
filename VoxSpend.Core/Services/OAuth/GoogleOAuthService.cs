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
/// Google OAuth service implementation with currency utilities
/// </summary>
public class GoogleOAuthService : IOAuthService
{
    private readonly IConfiguration _configuration;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IUserService _userService;
    private readonly ITokenService _tokenService;
    private readonly ICacheService _cacheService;

    public OAuthProvider Provider => OAuthProvider.Google;

    public GoogleOAuthService(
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
        var clientId = _configuration["Authentication:Google:ClientId"];
        
        if (string.IsNullOrEmpty(clientId))
        {
            throw new InvalidOperationException("Google OAuth Client ID is not configured");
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

        var authUrl = "https://accounts.google.com/o/oauth2/v2/auth";
        var scope = "openid profile email";

        var queryParams = new Dictionary<string, string>
        {
            { "client_id", clientId },
            { "redirect_uri", redirectUri },
            { "response_type", "code" },
            { "scope", scope },
            { "access_type", "offline" },
            { "prompt", "consent" }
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
            // Get user info from Google
            var googleUserInfo = await GetGoogleUserInfoInternalAsync(code, redirectUri);
            var oauthUserInfo = MapGoogleUserToOAuthUser(googleUserInfo);

            // Find or create user
            var user = await _userService.GetUserByEmailAsync(oauthUserInfo.Email);
            var isNewUser = user == null;

            if (user == null)
            {
                // Auto-detect currency from Google user's locale
                var defaultCurrency = GetCurrencyFromLocale(oauthUserInfo.Locale);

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

                // Mark user as email verified since Google already verified it
                user.IsEmailVerified = true;
                user.ExternalId = oauthUserInfo.Id;
                user.ExternalProvider = "Google";
                await _userService.UpdateUser(user);
            }
            else if (string.IsNullOrEmpty(user.ExternalId))
            {
                // Link existing account with Google
                user.ExternalId = oauthUserInfo.Id;
                user.ExternalProvider = "Google";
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
        var googleUserInfo = await GetGoogleUserInfoInternalAsync(code, redirectUri);
        return MapGoogleUserToOAuthUser(googleUserInfo);
    }

    public async Task<bool> LinkAccountAsync(Guid userId, string code, string redirectUri)
    {
        var user = await _userService.GetUserByIdAsync(userId);
        if (user == null)
        {
            throw new ArgumentException("User not found");
        }

        // Get Google user info
        var googleUserInfo = await GetGoogleUserInfoInternalAsync(code, redirectUri);
        var oauthUserInfo = MapGoogleUserToOAuthUser(googleUserInfo);

        // Check if another account is already linked to this Google account
        var existingUser = await _userService.GetUserByExternalIdAsync(oauthUserInfo.Id, "Google");
        if (existingUser != null && existingUser.Id != userId)
        {
            throw new InvalidOperationException("This Google account is already linked to another user");
        }

        // Link the Google account
        user.ExternalId = oauthUserInfo.Id;
        user.ExternalProvider = "Google";
        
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
        var clientId = _configuration["Authentication:Google:ClientId"];
        var clientSecret = _configuration["Authentication:Google:ClientSecret"];
        
        return !string.IsNullOrEmpty(clientId) && !string.IsNullOrEmpty(clientSecret);
    }

    #region Private Methods

    private async Task<GoogleUserInfo> GetGoogleUserInfoInternalAsync(string code, string redirectUri)
    {
        var clientId = _configuration["Authentication:Google:ClientId"];
        var clientSecret = _configuration["Authentication:Google:ClientSecret"];

        if (string.IsNullOrEmpty(clientId) || string.IsNullOrEmpty(clientSecret))
        {
            throw new InvalidOperationException("Google OAuth credentials are not configured properly");
        }

        try
        {
            // Step 1: Exchange authorization code for tokens
            var tokenEndpoint = "https://oauth2.googleapis.com/token";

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
                throw new InvalidOperationException($"Failed to exchange Google authorization code: {tokenResponse.StatusCode} - {errorContent}");
            }

            var tokenContent = await tokenResponse.Content.ReadFromJsonAsync<JsonElement>();
            
            if (!tokenContent.TryGetProperty("access_token", out var accessTokenProperty))
            {
                throw new InvalidOperationException("Google token response missing access_token");
            }

            var accessToken = accessTokenProperty.GetString();
            if (string.IsNullOrEmpty(accessToken))
            {
                throw new InvalidOperationException("Google access token is empty");
            }

            // Step 2: Get user information with the access token
            var userInfoEndpoint = "https://www.googleapis.com/oauth2/v2/userinfo";
            
            httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);
            
            var userInfoResponse = await httpClient.GetAsync(userInfoEndpoint);

            if (!userInfoResponse.IsSuccessStatusCode)
            {
                var errorContent = await userInfoResponse.Content.ReadAsStringAsync();
                throw new InvalidOperationException($"Failed to get Google user info: {userInfoResponse.StatusCode} - {errorContent}");
            }

            var userInfo = await userInfoResponse.Content.ReadFromJsonAsync<GoogleUserInfo>();
            
            if (userInfo == null || string.IsNullOrEmpty(userInfo.Email))
            {
                throw new InvalidOperationException("Invalid Google user info received");
            }

            return userInfo;
        }
        catch (HttpRequestException ex)
        {
            throw new InvalidOperationException($"Network error while communicating with Google: {ex.Message}", ex);
        }
        catch (TaskCanceledException ex)
        {
            throw new InvalidOperationException($"Timeout while communicating with Google: {ex.Message}", ex);
        }
    }

    private static OAuthUserInfo MapGoogleUserToOAuthUser(GoogleUserInfo googleUser)
    {
        return new OAuthUserInfo
        {
            Id = googleUser.Id,
            Email = googleUser.Email,
            Name = googleUser.Name,
            FirstName = googleUser.GivenName,
            LastName = googleUser.FamilyName,
            PictureUrl = googleUser.Picture,
            Locale = googleUser.Locale,
            EmailVerified = true, // Google always verifies emails
            Provider = OAuthProvider.Google
        };
    }

    private static string CreateRandomPassword()
    {
        return Guid.NewGuid().ToString() + Guid.NewGuid().ToString();
    }

    #endregion

    #region Currency Utilities

    /// <summary>
    /// Gets currency code from user's locale
    /// </summary>
    /// <param name="locale">User's locale (e.g., "en-US", "fr-FR")</param>
    /// <returns>Currency code</returns>
    public static CurrencyCode GetCurrencyFromLocale(string? locale)
    {
        if (string.IsNullOrEmpty(locale))
            return CurrencyCode.USD; // Default fallback

        // Normalize locale
        locale = locale.ToLowerInvariant();

        return LocaleToCurrencyMap.GetValueOrDefault(locale, CurrencyCode.USD);
    }

    /// <summary>
    /// Gets currency code from country code
    /// </summary>
    /// <param name="countryCode">ISO country code (e.g., "US", "FR")</param>
    /// <returns>Currency code</returns>
    public static CurrencyCode GetCurrencyFromCountry(string? countryCode)
    {
        if (string.IsNullOrEmpty(countryCode))
            return CurrencyCode.USD;

        countryCode = countryCode.ToUpperInvariant();
        return CountryToCurrencyMap.GetValueOrDefault(countryCode, CurrencyCode.USD);
    }

    /// <summary>
    /// Gets all supported locale to currency mappings
    /// </summary>
    public static Dictionary<string, CurrencyCode> GetSupportedLocales()
    {
        return new Dictionary<string, CurrencyCode>(LocaleToCurrencyMap);
    }

    private static readonly Dictionary<string, CurrencyCode> LocaleToCurrencyMap = new()
    {
        // English locales
        { "en-us", CurrencyCode.USD },
        { "en-ca", CurrencyCode.CAD },
        { "en-gb", CurrencyCode.GBP },
        { "en-au", CurrencyCode.AUD },
        { "en-nz", CurrencyCode.NZD },
        { "en-in", CurrencyCode.INR },
        { "en-sg", CurrencyCode.SGD },
        { "en-hk", CurrencyCode.HKD },
        { "en-za", CurrencyCode.ZAR },
        
        // European locales
        { "de", CurrencyCode.EUR },
        { "de-de", CurrencyCode.EUR },
        { "fr", CurrencyCode.EUR },
        { "fr-fr", CurrencyCode.EUR },
        { "es", CurrencyCode.EUR },
        { "es-es", CurrencyCode.EUR },
        { "it", CurrencyCode.EUR },
        { "it-it", CurrencyCode.EUR },
        { "pt", CurrencyCode.EUR },
        { "pt-pt", CurrencyCode.EUR },
        { "nl", CurrencyCode.EUR },
        { "nl-nl", CurrencyCode.EUR },
        { "fi", CurrencyCode.EUR },
        { "fi-fi", CurrencyCode.EUR },
        
        // Other European countries
        { "pl", CurrencyCode.PLN },
        { "pl-pl", CurrencyCode.PLN },
        { "ru", CurrencyCode.RUB },
        { "ru-ru", CurrencyCode.RUB },
        { "sv", CurrencyCode.SEK },
        { "sv-se", CurrencyCode.SEK },
        { "no", CurrencyCode.NOK },
        { "no-no", CurrencyCode.NOK },
        { "da", CurrencyCode.DKK },
        { "da-dk", CurrencyCode.DKK },
        { "cs", CurrencyCode.CZK },
        { "cs-cz", CurrencyCode.CZK },
        { "hu", CurrencyCode.HUF },
        { "hu-hu", CurrencyCode.HUF },
        { "tr", CurrencyCode.TRY },
        { "tr-tr", CurrencyCode.TRY },
        
        // Asian locales
        { "ja", CurrencyCode.JPY },
        { "ja-jp", CurrencyCode.JPY },
        { "ko", CurrencyCode.KRW },
        { "ko-kr", CurrencyCode.KRW },
        { "zh", CurrencyCode.CNY },
        { "zh-cn", CurrencyCode.CNY },
        { "th", CurrencyCode.THB },
        { "th-th", CurrencyCode.THB },
        { "vi", CurrencyCode.VND },
        { "vi-vn", CurrencyCode.VND },
        
        // Americas
        { "pt-br", CurrencyCode.BRL },
        { "es-mx", CurrencyCode.MXN },
        { "es-ar", CurrencyCode.ARS },
        { "es-cl", CurrencyCode.CLP },
        { "es-co", CurrencyCode.COP },
        { "es-pe", CurrencyCode.PEN }
    };

    private static readonly Dictionary<string, CurrencyCode> CountryToCurrencyMap = new()
    {
        { "US", CurrencyCode.USD },
        { "CA", CurrencyCode.CAD },
        { "GB", CurrencyCode.GBP },
        { "AU", CurrencyCode.AUD },
        { "NZ", CurrencyCode.NZD },
        { "IN", CurrencyCode.INR },
        { "SG", CurrencyCode.SGD },
        { "HK", CurrencyCode.HKD },
        { "ZA", CurrencyCode.ZAR },
        { "DE", CurrencyCode.EUR },
        { "FR", CurrencyCode.EUR },
        { "ES", CurrencyCode.EUR },
        { "IT", CurrencyCode.EUR },
        { "PT", CurrencyCode.EUR },
        { "NL", CurrencyCode.EUR },
        { "FI", CurrencyCode.EUR },
        { "PL", CurrencyCode.PLN },
        { "RU", CurrencyCode.RUB },
        { "SE", CurrencyCode.SEK },
        { "NO", CurrencyCode.NOK },
        { "DK", CurrencyCode.DKK },
        { "CZ", CurrencyCode.CZK },
        { "HU", CurrencyCode.HUF },
        { "TR", CurrencyCode.TRY },
        { "JP", CurrencyCode.JPY },
        { "KR", CurrencyCode.KRW },
        { "CN", CurrencyCode.CNY },
        { "TH", CurrencyCode.THB },
        { "VN", CurrencyCode.VND },
        { "BR", CurrencyCode.BRL },
        { "MX", CurrencyCode.MXN },
        { "AR", CurrencyCode.ARS },
        { "CL", CurrencyCode.CLP },
        { "CO", CurrencyCode.COP },
        { "PE", CurrencyCode.PEN }
    };

    #endregion
}

/// <summary>
/// Google user information model
/// </summary>
public class GoogleUserInfo
{
    [JsonPropertyName("sub")]
    public string Id { get; set; } = string.Empty;
    
    [JsonPropertyName("email")]
    public string Email { get; set; } = string.Empty;
    
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;
    
    [JsonPropertyName("given_name")]
    public string GivenName { get; set; } = string.Empty;
    
    [JsonPropertyName("family_name")]
    public string FamilyName { get; set; } = string.Empty;
    
    [JsonPropertyName("picture")]
    public string Picture { get; set; } = string.Empty;
    
    [JsonPropertyName("locale")]
    public string Locale { get; set; } = string.Empty;
}