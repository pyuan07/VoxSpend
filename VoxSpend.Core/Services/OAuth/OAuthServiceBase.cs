using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using NLog;
using VoxSpend.Core.Configuration;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Models.OAuth;
using VoxSpend.Data.Enums;

namespace VoxSpend.Core.Services.OAuth;

/// <summary>
/// A sign-in step with the provider failed. The message is safe to show; the details are in the log.
/// </summary>
public class OAuthProviderException : InvalidOperationException
{
    public OAuthProviderException(string message, Exception? inner = null) : base(message, inner) { }
}

/// <summary>
/// The authorization-code flow every provider shares: the sign-in URL, exchanging the code, signing in or
/// linking through <see cref="OAuthAccountResolver"/>, and error handling. Providers supply their endpoints
/// and how to read the user.
/// </summary>
/// <remarks>
/// Error messages that reach the client never contain provider responses or exception text: those can
/// hold internal details, so they are logged instead.
/// </remarks>
public abstract class OAuthServiceBase : IOAuthService
{
    private static readonly Logger Log = LogManager.GetCurrentClassLogger();

    private readonly IConfiguration _configuration;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IUserService _userService;
    private readonly ITokenService _tokenService;
    private readonly IRefreshTokenService _refreshTokenService;

    protected OAuthServiceBase(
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

    public abstract OAuthProvider Provider { get; }

    /// <summary>The provider's name as stored with linked identities ("Google", "Microsoft").</summary>
    protected string Name => Provider.ToString();

    protected abstract string AuthorizeEndpoint { get; }
    protected abstract string TokenEndpoint { get; }
    protected abstract string Scope { get; }

    /// <summary>Provider-specific query parameters for the sign-in URL.</summary>
    protected virtual IEnumerable<KeyValuePair<string, string>> ExtraAuthParameters => [];

    /// <summary>
    /// Reads the user from the token response (and the provider's user-info endpoint), with the currency
    /// a new account starts with. Throw <see cref="OAuthProviderException"/> for an unusable response.
    /// </summary>
    protected abstract Task<(OAuthUserInfo User, CurrencyCode Currency)> ReadUserAsync(HttpClient client, JsonElement tokenResponse);

    private string? ClientId => _configuration[$"Authentication:{Name}:ClientId"];
    private string? ClientSecret => _configuration[$"Authentication:{Name}:ClientSecret"];

    public Task<string> GetAuthUrlAsync(string redirectUri, string? state = null)
    {
        var clientId = ConfigurationPlaceholder.UsableOrNull(ClientId);
        if (clientId == null)
            throw new InvalidOperationException($"{Name} sign-in is not configured");
        if (string.IsNullOrEmpty(redirectUri))
            throw new ArgumentException("Redirect URI cannot be null or empty", nameof(redirectUri));
        if (!Uri.TryCreate(redirectUri, UriKind.Absolute, out _))
            throw new ArgumentException("Invalid redirect URI format", nameof(redirectUri));

        var query = new List<KeyValuePair<string, string>>
        {
            new("client_id", clientId),
            new("redirect_uri", redirectUri),
            new("response_type", "code"),
            new("scope", Scope),
        };
        query.AddRange(ExtraAuthParameters);
        if (!string.IsNullOrEmpty(state))
            query.Add(new("state", state));

        var queryString = string.Join("&", query.Select(p => $"{p.Key}={Uri.EscapeDataString(p.Value)}"));
        return Task.FromResult($"{AuthorizeEndpoint}?{queryString}");
    }

    public async Task<OAuthResult> HandleCallbackAsync(string code, string redirectUri, string? state = null)
    {
        try
        {
            var (userInfo, currency) = await GetUserAsync(code, redirectUri);

            var (user, isNewUser) = await new OAuthAccountResolver(_userService, _refreshTokenService)
                .ResolveAsync(userInfo, Name, currency);

            user.LastLogin = DateTimeOffset.UtcNow;
            await _userService.UpdateUser(user);

            return new OAuthResult
            {
                Success = true,
                UserInfo = userInfo,
                AccessToken = _tokenService.GenerateJwtToken(user),
                RefreshToken = await _refreshTokenService.IssueAsync(user.Id),
                IsNewUser = isNewUser
            };
        }
        catch (Exception ex) when (ex is OAuthSignInRefusedException or OAuthProviderException)
        {
            // Written for the user (and already logged where it came from)
            return new OAuthResult { Success = false, ErrorMessage = ex.Message };
        }
        catch (Exception ex)
        {
            Log.Error(ex, "{Provider} sign-in failed", Name);
            return new OAuthResult { Success = false, ErrorMessage = SignInFailedMessage };
        }
    }

    public async Task<bool> LinkAccountAsync(Guid userId, string code, string redirectUri)
    {
        _ = await _userService.GetUserByIdAsync(userId) ?? throw new ArgumentException("User not found");

        var (userInfo, _) = await GetUserAsync(code, redirectUri);

        var existingUser = await _userService.GetUserByExternalIdAsync(userInfo.Id, Name);
        if (existingUser != null && existingUser.Id != userId)
            throw new InvalidOperationException($"This {Name} account is already linked to another user");

        // LinkExternalLoginAsync refuses a second identity of the same provider
        await _userService.LinkExternalLoginAsync(userId, Name, userInfo.Id);
        return true;
    }

    public Task<bool> IsAvailableAsync() =>
        Task.FromResult(ConfigurationPlaceholder.IsUsable(ClientId) && ConfigurationPlaceholder.IsUsable(ClientSecret));

    private string SignInFailedMessage => $"{Name} sign-in could not be completed. Please try again.";

    /// <summary>
    /// Exchanges the code for tokens and reads the user. Every failure becomes an
    /// <see cref="OAuthProviderException"/> with a message fit for the user; the cause is logged.
    /// </summary>
    private async Task<(OAuthUserInfo User, CurrencyCode Currency)> GetUserAsync(string code, string redirectUri)
    {
        var clientId = ConfigurationPlaceholder.UsableOrNull(ClientId);
        var clientSecret = ConfigurationPlaceholder.UsableOrNull(ClientSecret);
        if (clientId == null || clientSecret == null)
        {
            Log.Error("{Provider} sign-in is not configured (set its ClientId and ClientSecret under Authentication)", Name);
            throw new OAuthProviderException($"{Name} sign-in isn't available right now.");
        }

        try
        {
            using var client = _httpClientFactory.CreateClient();
            using var form = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["client_id"] = clientId,
                ["client_secret"] = clientSecret,
                ["code"] = code,
                ["redirect_uri"] = redirectUri,
                ["grant_type"] = "authorization_code",
            });
            using var response = await client.PostAsync(TokenEndpoint, form);

            if (!response.IsSuccessStatusCode)
            {
                // Usually an expired or reused code; the body says which (it holds no secrets)
                Log.Warn("{Provider} code exchange failed: {Status} {Body}", Name, (int)response.StatusCode,
                    Truncate(await response.Content.ReadAsStringAsync(), 500));
                throw new OAuthProviderException(SignInFailedMessage);
            }

            var tokenResponse = await response.Content.ReadFromJsonAsync<JsonElement>();
            return await ReadUserAsync(client, tokenResponse);
        }
        catch (OAuthProviderException)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or NotSupportedException)
        {
            Log.Warn(ex, "Could not reach {Provider} to complete sign-in", Name);
            throw new OAuthProviderException($"Couldn't reach {Name}. Please try again.", ex);
        }
        catch (Exception ex)
        {
            // A response we couldn't read (e.g. a malformed ID token). Linking passes this exception's
            // message to the client, so the original one must not escape.
            Log.Warn(ex, "Unusable {Provider} sign-in response", Name);
            throw new OAuthProviderException(SignInFailedMessage, ex);
        }
    }

    /// <summary>The access token from a token response; throws when there is none.</summary>
    protected string RequireAccessToken(JsonElement tokenResponse)
    {
        if (tokenResponse.ValueKind == JsonValueKind.Object
            && tokenResponse.TryGetProperty("access_token", out var token)
            && token.GetString() is { Length: > 0 } accessToken)
            return accessToken;

        Log.Warn("{Provider} token response had no access token", Name);
        throw new OAuthProviderException(SignInFailedMessage);
    }

    /// <summary>GETs the provider's user-info endpoint with the access token.</summary>
    protected async Task<T> GetUserInfoAsync<T>(HttpClient client, string endpoint, string accessToken) where T : class
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, endpoint);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        using var response = await client.SendAsync(request);

        if (!response.IsSuccessStatusCode)
        {
            Log.Warn("{Provider} user info request failed: {Status} {Body}", Name, (int)response.StatusCode,
                Truncate(await response.Content.ReadAsStringAsync(), 500));
            throw new OAuthProviderException(SignInFailedMessage);
        }

        return await response.Content.ReadFromJsonAsync<T>() ?? throw InvalidUserInfo();
    }

    /// <summary>For a user-info response that lacks what sign-in needs.</summary>
    protected OAuthProviderException InvalidUserInfo()
    {
        Log.Warn("{Provider} returned incomplete user info", Name);
        return new OAuthProviderException(SignInFailedMessage);
    }

    private static string Truncate(string text, int max) => text.Length <= max ? text : text[..max];
}
