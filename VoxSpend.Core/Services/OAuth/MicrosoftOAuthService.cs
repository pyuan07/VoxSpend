using System.IdentityModel.Tokens.Jwt;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Models.OAuth;
using VoxSpend.Data.Enums;

namespace VoxSpend.Core.Services.OAuth;

/// <summary>
/// Sign-in with a Microsoft account, personal or work/school (OAuth 2.0 authorization code flow).
/// </summary>
public class MicrosoftOAuthService : OAuthServiceBase
{
    public MicrosoftOAuthService(
        IConfiguration configuration,
        IHttpClientFactory httpClientFactory,
        IUserService userService,
        ITokenService tokenService,
        IRefreshTokenService refreshTokenService)
        : base(configuration, httpClientFactory, userService, tokenService, refreshTokenService)
    {
    }

    public override OAuthProvider Provider => OAuthProvider.Microsoft;

    protected override string AuthorizeEndpoint => "https://login.microsoftonline.com/common/oauth2/v2.0/authorize";
    protected override string TokenEndpoint => "https://login.microsoftonline.com/common/oauth2/v2.0/token";
    protected override string Scope => "openid profile email User.Read"; // User.Read: Microsoft Graph /me
    protected override IEnumerable<KeyValuePair<string, string>> ExtraAuthParameters => [new("response_mode", "query")];

    protected override async Task<(OAuthUserInfo User, CurrencyCode Currency)> ReadUserAsync(HttpClient client, JsonElement tokenResponse)
    {
        var accessToken = RequireAccessToken(tokenResponse);

        // The ID token came straight from Microsoft's token endpoint over TLS, so its claims can be read
        // without re-validating the signature (OIDC Core 3.1.3.7). tid tells us whether this is a
        // personal account, the only kind whose email Microsoft has verified.
        string? tenantId = null, idTokenEmail = null;
        if (tokenResponse.TryGetProperty("id_token", out var idTokenProperty) && idTokenProperty.GetString() is { Length: > 0 } idToken)
        {
            var claims = new JwtSecurityTokenHandler().ReadJwtToken(idToken).Claims.ToList();
            tenantId = claims.FirstOrDefault(c => c.Type == "tid")?.Value;
            idTokenEmail = claims.FirstOrDefault(c => c.Type == "email")?.Value;
        }

        var microsoft = await GetUserInfoAsync<MicrosoftUserInfo>(client, "https://graph.microsoft.com/v1.0/me", accessToken);
        if (string.IsNullOrEmpty(microsoft.Id))
            throw InvalidUserInfo();
        microsoft.TenantId = tenantId;
        microsoft.IdTokenEmail = idTokenEmail;

        var user = new OAuthUserInfo
        {
            Id = microsoft.Id,
            Email = microsoft.VerifiedEmail ?? microsoft.Mail ?? microsoft.UserPrincipalName,
            Name = microsoft.DisplayName,
            FirstName = microsoft.GivenName,
            LastName = microsoft.Surname,
            PictureUrl = null, // Microsoft Graph needs another call for the profile photo
            Locale = microsoft.PreferredLanguage,
            // Work/school accounts: mail and UPN are set by the tenant admin and prove nothing
            EmailVerified = microsoft.VerifiedEmail != null,
            Provider = OAuthProvider.Microsoft
        };
        return (user, OAuthCurrencyGuess.Guess(microsoft.PreferredLanguage, microsoft.Country));
    }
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