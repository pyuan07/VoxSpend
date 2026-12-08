using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using System.Text;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Moq;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Services.OAuth;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;

namespace VoxSpend.Tests.Unit.OAuth;

/// <summary>
/// Scenario: someone signs in with Google or Microsoft. Whatever goes wrong with the provider or the
/// server, the message they see never contains provider responses or exception text.
/// </summary>
[TestFixture]
public class OAuthServiceTests
{
    private const string GoogleToken = "https://oauth2.googleapis.com/token";
    private const string GoogleUserInfo = "https://www.googleapis.com/oauth2/v2/userinfo";
    private const string MicrosoftToken = "https://login.microsoftonline.com/common/oauth2/v2.0/token";
    private const string MicrosoftGraphMe = "https://graph.microsoft.com/v1.0/me";

    private Mock<IUserService> _users = null!;
    private Mock<ITokenService> _tokens = null!;
    private Mock<IRefreshTokenService> _refreshTokens = null!;
    private FakeHandler _http = null!;

    [SetUp]
    public void SetUp()
    {
        _users = new Mock<IUserService>();
        _tokens = new Mock<ITokenService>();
        _refreshTokens = new Mock<IRefreshTokenService>();
        _http = new FakeHandler();
    }

    [TearDown]
    public void TearDown() => _http.Dispose();

    private GoogleOAuthService Google(bool configured = true) =>
        new(Config(configured), Factory(), _users.Object, _tokens.Object, _refreshTokens.Object);

    private MicrosoftOAuthService Microsoft() =>
        new(Config(true), Factory(), _users.Object, _tokens.Object, _refreshTokens.Object);

    private static IConfiguration Config(bool configured) => new ConfigurationBuilder()
        .AddInMemoryCollection(configured
            ? new Dictionary<string, string?>
            {
                ["Authentication:Google:ClientId"] = "google-client",
                ["Authentication:Google:ClientSecret"] = "google-secret",
                ["Authentication:Microsoft:ClientId"] = "ms-client",
                ["Authentication:Microsoft:ClientSecret"] = "ms-secret",
            }
            : new Dictionary<string, string?>())
        .Build();

    private IHttpClientFactory Factory()
    {
        var factory = new Mock<IHttpClientFactory>();
        factory.Setup(f => f.CreateClient(It.IsAny<string>())).Returns(() => new HttpClient(_http, disposeHandler: false));
        return factory.Object;
    }

    [Test]
    public async Task TokenExchangeRejected_ShowsAGenericMessage_NotTheProviderResponse()
    {
        _http.Respond(GoogleToken, HttpStatusCode.BadRequest, """{"error":"invalid_grant","error_description":"internal-detail"}""");

        var result = await Google().HandleCallbackAsync("code", "https://app.example/login");

        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be("Google sign-in could not be completed. Please try again.");
    }

    [Test]
    public async Task ProviderUnreachable_SaysSo_WithoutTheExceptionText()
    {
        _http.Throw(GoogleToken, new HttpRequestException("Connection refused (10.0.0.5:443)"));

        var result = await Google().HandleCallbackAsync("code", "https://app.example/login");

        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be("Couldn't reach Google. Please try again.");
    }

    [Test]
    public async Task UnexpectedServerError_IsNotEchoed()
    {
        RespondWithGoogleUser();
        _users.Setup(u => u.GetUserByExternalIdAsync("g-1", "Google"))
            .ThrowsAsync(new InvalidOperationException("Npgsql: relation \"Users\" does not exist"));

        var result = await Google().HandleCallbackAsync("code", "https://app.example/login");

        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be("Google sign-in could not be completed. Please try again.");
    }

    [Test]
    public async Task NotConfigured_SaysSignInIsUnavailable_WithoutConfigurationKeys()
    {
        var result = await Google(configured: false).HandleCallbackAsync("code", "https://app.example/login");

        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be("Google sign-in isn't available right now.");
        _http.Requests.Should().BeEmpty();
    }

    [Test]
    public async Task LinkedUser_SignsIn()
    {
        RespondWithGoogleUser();
        var user = new User { Id = Guid.NewGuid(), Email = "ann@example.com", Username = "ann", PasswordHash = "x" };
        _users.Setup(u => u.GetUserByExternalIdAsync("g-1", "Google")).ReturnsAsync(user);
        _tokens.Setup(t => t.GenerateJwtToken(user)).Returns("jwt");
        _refreshTokens.Setup(r => r.IssueAsync(user.Id)).ReturnsAsync("refresh");

        var result = await Google().HandleCallbackAsync("the-code", "https://app.example/login");

        result.Success.Should().BeTrue();
        result.AccessToken.Should().Be("jwt");
        result.RefreshToken.Should().Be("refresh");
        result.IsNewUser.Should().BeFalse();
        _http.Requests.Should().Contain(r => r.Uri == GoogleUserInfo && r.Authorization == "Bearer google-access");
        _http.Requests.Single(r => r.Uri == GoogleToken).Body.Should().Contain("code=the-code");
    }

    [Test]
    public async Task LinkingAnIdentityOwnedByAnotherUser_IsRefused()
    {
        RespondWithGoogleUser();
        var me = Guid.NewGuid();
        _users.Setup(u => u.GetUserByIdAsync(me)).ReturnsAsync(NewUser(me));
        _users.Setup(u => u.GetUserByExternalIdAsync("g-1", "Google")).ReturnsAsync(NewUser(Guid.NewGuid()));

        var act = () => Google().LinkAccountAsync(me, "code", "https://app.example/profile");

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("This Google account is already linked to another user");
        _users.Verify(u => u.LinkExternalLoginAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Test]
    public async Task GoogleUrl_AsksOnlyForSignIn_AndCarriesTheState()
    {
        var url = await Google().GetAuthUrlAsync("https://app.example/login", "google.abc");

        url.Should().StartWith("https://accounts.google.com/o/oauth2/v2/auth?client_id=google-client&");
        url.Should().Contain("redirect_uri=https%3A%2F%2Fapp.example%2Flogin")
            .And.Contain("scope=openid%20profile%20email")
            .And.Contain("state=google.abc");
        // No offline access: the app never uses Google refresh tokens, and prompt=consent showed the consent screen every time
        url.Should().NotContain("access_type").And.NotContain("prompt");
    }

    [Test]
    public async Task MicrosoftUrl_ReturnsTheCodeInTheQuery()
    {
        var url = await Microsoft().GetAuthUrlAsync("https://app.example/login", "microsoft.abc");

        url.Should().StartWith("https://login.microsoftonline.com/common/oauth2/v2.0/authorize?client_id=ms-client&");
        url.Should().Contain("response_mode=query").And.Contain("scope=openid%20profile%20email%20User.Read");
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task IsAvailable_NeedsClientIdAndSecret(bool configured)
    {
        (await Google(configured).IsAvailableAsync()).Should().Be(configured);
    }

    [Test]
    public async Task MicrosoftPersonalAccount_EmailFromTheIdTokenCountsAsVerified()
    {
        var user = SignInAsLinkedMicrosoftUser(
            IdToken(("tid", MicrosoftUserInfo.PersonalAccountsTenantId), ("email", "ann@outlook.com")),
            """{"id":"ms-1","mail":null,"userPrincipalName":"ann@outlook.com","displayName":"Ann","preferredLanguage":"en-GB"}""");

        var result = await Microsoft().HandleCallbackAsync("code", "https://app.example/login");

        result.Success.Should().BeTrue();
        result.UserInfo!.Id.Should().Be("ms-1");
        result.UserInfo.Email.Should().Be("ann@outlook.com");
        result.UserInfo.EmailVerified.Should().BeTrue();
        _http.Requests.Should().Contain(r => r.Uri == MicrosoftGraphMe && r.Authorization == "Bearer ms-access");
        user.LastLogin.Should().NotBeNull();
    }

    [Test]
    public async Task MicrosoftWorkAccount_MailIsUsedButNotTrusted()
    {
        SignInAsLinkedMicrosoftUser(
            IdToken(("tid", Guid.NewGuid().ToString()), ("email", "boss@contoso.com")),
            """{"id":"ms-1","mail":"boss@contoso.com","userPrincipalName":"boss@contoso.com","displayName":"Boss"}""");

        var result = await Microsoft().HandleCallbackAsync("code", "https://app.example/login");

        result.Success.Should().BeTrue();
        result.UserInfo!.Email.Should().Be("boss@contoso.com");
        result.UserInfo.EmailVerified.Should().BeFalse();
    }

    [Test]
    public async Task MicrosoftTokenWithoutAccessToken_ShowsAGenericMessage()
    {
        _http.Respond(MicrosoftToken, HttpStatusCode.OK, """{"token_type":"Bearer"}""");

        var result = await Microsoft().HandleCallbackAsync("code", "https://app.example/login");

        result.ErrorMessage.Should().Be("Microsoft sign-in could not be completed. Please try again.");
        _http.Requests.Should().NotContain(r => r.Uri == MicrosoftGraphMe);
    }

    [TestCase(HttpStatusCode.Unauthorized, """{"error":{"code":"InvalidAuthenticationToken"}}""")]
    [TestCase(HttpStatusCode.OK, """{"id":"","displayName":"No id"}""")]
    public async Task MicrosoftUserInfoUnusable_ShowsAGenericMessage(HttpStatusCode status, string body)
    {
        _http.Respond(MicrosoftToken, HttpStatusCode.OK, """{"access_token":"ms-access"}""");
        _http.Respond(MicrosoftGraphMe, status, body);

        var result = await Microsoft().HandleCallbackAsync("code", "https://app.example/login");

        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be("Microsoft sign-in could not be completed. Please try again.");
    }

    [TestCase("\"not-a-jwt\"")]
    [TestCase("42")]
    public async Task MicrosoftMalformedIdToken_ShowsAGenericMessage(string idToken)
    {
        _http.Respond(MicrosoftToken, HttpStatusCode.OK, $$"""{"access_token":"ms-access","id_token":{{idToken}}}""");

        var result = await Microsoft().HandleCallbackAsync("code", "https://app.example/login");

        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be("Microsoft sign-in could not be completed. Please try again.");
    }

    [Test]
    public async Task Linking_MalformedIdToken_ThrowsTheGenericMessage_NotTheParserError()
    {
        _http.Respond(MicrosoftToken, HttpStatusCode.OK, """{"access_token":"ms-access","id_token":"not-a-jwt"}""");
        var me = Guid.NewGuid();
        _users.Setup(u => u.GetUserByIdAsync(me)).ReturnsAsync(NewUser(me));

        var act = () => Microsoft().LinkAccountAsync(me, "code", "https://app.example/profile");

        await act.Should().ThrowAsync<OAuthProviderException>()
            .WithMessage("Microsoft sign-in could not be completed. Please try again.");
        _users.Verify(u => u.LinkExternalLoginAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Test]
    public async Task Linking_AddsTheIdentityToTheSignedInUser()
    {
        RespondWithGoogleUser();
        var me = Guid.NewGuid();
        _users.Setup(u => u.GetUserByIdAsync(me)).ReturnsAsync(NewUser(me));

        (await Google().LinkAccountAsync(me, "code", "https://app.example/profile")).Should().BeTrue();

        _users.Verify(u => u.LinkExternalLoginAsync(me, "Google", "g-1"), Times.Once);
    }

    [Test]
    public async Task Linking_UnknownUser_IsRefusedBeforeCallingTheProvider()
    {
        var act = () => Google().LinkAccountAsync(Guid.NewGuid(), "code", "https://app.example/profile");

        await act.Should().ThrowAsync<ArgumentException>();
        _http.Requests.Should().BeEmpty();
    }

    [Test]
    public async Task Url_NotConfigured_Throws()
    {
        var act = () => Google(configured: false).GetAuthUrlAsync("https://app.example/login", "google.abc");

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("Google sign-in is not configured");
    }

    [TestCase("")]
    [TestCase("not a uri")]
    public async Task Url_InvalidRedirect_Throws(string redirectUri)
    {
        var act = () => Google().GetAuthUrlAsync(redirectUri, "google.abc");

        await act.Should().ThrowAsync<ArgumentException>();
    }

    private User SignInAsLinkedMicrosoftUser(string idToken, string graphJson)
    {
        _http.Respond(MicrosoftToken, HttpStatusCode.OK, $$"""{"access_token":"ms-access","id_token":"{{idToken}}"}""");
        _http.Respond(MicrosoftGraphMe, HttpStatusCode.OK, graphJson);
        var user = NewUser(Guid.NewGuid());
        _users.Setup(u => u.GetUserByExternalIdAsync("ms-1", "Microsoft")).ReturnsAsync(user);
        _tokens.Setup(t => t.GenerateJwtToken(user)).Returns("jwt");
        _refreshTokens.Setup(r => r.IssueAsync(user.Id)).ReturnsAsync("refresh");
        return user;
    }

    private static string IdToken(params (string Type, string Value)[] claims) =>
        new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(claims: claims.Select(c => new Claim(c.Type, c.Value))));

    private static User NewUser(Guid id) => new() { Id = id, Email = $"{id}@example.com", Username = id.ToString(), PasswordHash = "x" };

    private void RespondWithGoogleUser()
    {
        _http.Respond(GoogleToken, HttpStatusCode.OK, """{"access_token":"google-access"}""");
        _http.Respond(GoogleUserInfo, HttpStatusCode.OK,
            """{"id":"g-1","email":"ann@example.com","verified_email":true,"name":"Ann","locale":"en-GB"}""");
    }

    private sealed record SentRequest(string Uri, string? Authorization, string Body);

    private sealed class FakeHandler : HttpMessageHandler
    {
        private readonly Dictionary<string, Func<HttpResponseMessage>> _routes = new();
        public List<SentRequest> Requests { get; } = new();

        public void Respond(string uri, HttpStatusCode status, string json) =>
            _routes[uri] = () => new HttpResponseMessage(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

        public void Throw(string uri, Exception ex) => _routes[uri] = () => throw ex;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var uri = request.RequestUri!.GetLeftPart(UriPartial.Path);
            var body = request.Content == null ? "" : await request.Content.ReadAsStringAsync(cancellationToken);
            Requests.Add(new SentRequest(uri, request.Headers.Authorization?.ToString(), body));
            return _routes.TryGetValue(uri, out var respond) ? respond() : new HttpResponseMessage(HttpStatusCode.NotFound);
        }
    }
}
