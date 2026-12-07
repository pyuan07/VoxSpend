using System.Net;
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
