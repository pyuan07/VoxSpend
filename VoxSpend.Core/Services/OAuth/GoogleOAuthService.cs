using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Models.OAuth;
using VoxSpend.Data.Enums;

namespace VoxSpend.Core.Services.OAuth;

/// <summary>
/// Sign-in with Google (OAuth 2.0 authorization code flow).
/// </summary>
public class GoogleOAuthService : OAuthServiceBase
{
    public GoogleOAuthService(
        IConfiguration configuration,
        IHttpClientFactory httpClientFactory,
        IUserService userService,
        ITokenService tokenService,
        IRefreshTokenService refreshTokenService)
        : base(configuration, httpClientFactory, userService, tokenService, refreshTokenService)
    {
    }

    public override OAuthProvider Provider => OAuthProvider.Google;

    protected override string AuthorizeEndpoint => "https://accounts.google.com/o/oauth2/v2/auth";
    protected override string TokenEndpoint => "https://oauth2.googleapis.com/token";
    protected override string Scope => "openid profile email";

    protected override async Task<(OAuthUserInfo User, CurrencyCode Currency)> ReadUserAsync(HttpClient client, JsonElement tokenResponse)
    {
        var accessToken = RequireAccessToken(tokenResponse);
        var google = await GetUserInfoAsync<GoogleUserInfo>(client, "https://www.googleapis.com/oauth2/v2/userinfo", accessToken);
        if (string.IsNullOrEmpty(google.Id) || string.IsNullOrEmpty(google.Email))
            throw InvalidUserInfo();

        var user = new OAuthUserInfo
        {
            Id = google.Id,
            Email = google.Email,
            Name = google.Name,
            FirstName = google.GivenName,
            LastName = google.FamilyName,
            PictureUrl = google.Picture,
            Locale = google.Locale,
            EmailVerified = google.VerifiedEmail,
            Provider = OAuthProvider.Google
        };
        return (user, OAuthCurrencyGuess.Guess(google.Locale));
    }
}

/// <summary>
/// Google user information model
/// </summary>
public class GoogleUserInfo
{
    // The v2 userinfo endpoint returns "id" (the OpenID Connect endpoint would return "sub")
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;
    
    [JsonPropertyName("email")]
    public string Email { get; set; } = string.Empty;

    [JsonPropertyName("verified_email")]
    public bool VerifiedEmail { get; set; }
    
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