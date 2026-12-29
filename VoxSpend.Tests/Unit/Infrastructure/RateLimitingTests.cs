using System.Net;
using System.Security.Claims;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VoxSpend.WebApi.Configuration;
using VoxSpend.WebApi.Extensions;

namespace VoxSpend.Tests.Unit.Infrastructure;

/// <summary>
/// Scenario: anonymous auth endpoints are limited per client IP (a valid token for some account can't buy a fresh
/// bucket), signed-in API calls per user, and the Worker's CF-Connecting-IP counts only with the shared proxy secret.
/// </summary>
[TestFixture]
public class RateLimitingTests
{
    private const string Secret = "proxy-secret-value";

    private static DefaultHttpContext Context(string remoteIp, string? userId = null, params (string Name, string Value)[] headers)
    {
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.Parse(remoteIp);
        foreach (var (name, value) in headers)
            context.Request.Headers[name] = value;
        if (userId != null)
            context.User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, userId) }, "test"));
        return context;
    }

    [Test]
    public void SignedInCaller_IsPartitionedByUser_ForTheGeneralPolicies()
    {
        RateLimitingExtensions.GetClientIdentifier(Context("10.0.0.1", "42")).Should().Be("user_42");
    }

    [Test]
    public void AuthPolicies_IgnoreTheUser_AndUseTheIp()
    {
        RateLimitingExtensions.GetClientIpIdentifier(Context("10.0.0.1", "42")).Should().Be("ip_10.0.0.1");
    }

    [Test]
    public void CfConnectingIp_IsTrusted_OnlyWithTheProxySecret()
    {
        var withSecret = Context("172.70.0.1", null, ("CF-Connecting-IP", "203.0.113.9"), (RateLimitingExtensions.ProxySecretHeaderName, Secret));
        var wrongSecret = Context("172.70.0.1", null, ("CF-Connecting-IP", "203.0.113.9"), (RateLimitingExtensions.ProxySecretHeaderName, "guess"));
        var noSecretConfigured = Context("172.70.0.1", null, ("CF-Connecting-IP", "203.0.113.9"), (RateLimitingExtensions.ProxySecretHeaderName, Secret));

        RateLimitingExtensions.GetClientIpIdentifier(withSecret, Secret).Should().Be("ip_203.0.113.9");
        RateLimitingExtensions.GetClientIpIdentifier(wrongSecret, Secret).Should().Be("ip_172.70.0.1");
        RateLimitingExtensions.GetClientIpIdentifier(noSecretConfigured).Should().Be("ip_172.70.0.1");
    }

    [Test]
    public void InvalidCfConnectingIp_FallsBackToTheConnection()
    {
        var context = Context("172.70.0.1", null, ("CF-Connecting-IP", "not-an-ip"), (RateLimitingExtensions.ProxySecretHeaderName, Secret));

        RateLimitingExtensions.GetClientIpIdentifier(context, Secret).Should().Be("ip_172.70.0.1");
    }

    [Test]
    public void ProxySecret_CanComeFromTheRequestServices()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Proxy:SharedSecret"] = Secret })
            .Build();
        var context = Context("172.70.0.1", null, ("CF-Connecting-IP", "203.0.113.9"), (RateLimitingExtensions.ProxySecretHeaderName, Secret));
        context.RequestServices = new ServiceCollection().AddSingleton<IConfiguration>(configuration).BuildServiceProvider();

        RateLimitingExtensions.GetClientIpIdentifier(context).Should().Be("ip_203.0.113.9");
    }

    [Test]
    public void NoAddressAtAll_UsesOneSharedBucket()
    {
        RateLimitingExtensions.GetClientIpIdentifier(new DefaultHttpContext()).Should().Be("unknown");
    }

    [Test]
    public void NullNestedSection_IsAValidationError()
    {
        var options = new RateLimitOptions { Auth = null! };

        var results = options.Validate(new System.ComponentModel.DataAnnotations.ValidationContext(options)).ToList();

        results.Should().ContainSingle(r => r.MemberNames.Contains("Auth"));
    }

    private static async Task<TestServer> StartAsync(Dictionary<string, string?> settings)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Configuration.AddInMemoryCollection(settings);
        builder.Services.AddVoxSpendRateLimiting(builder.Configuration);

        var app = builder.Build();
        app.UseRateLimiter();
        foreach (var policy in new[] { "AuthPolicy", "RefreshPolicy", "RegisterPolicy", "DemoPolicy", "PasswordResetPolicy", "ApiPolicy", "GlobalPolicy" })
            app.MapGet($"/{policy}", () => "ok").RequireRateLimiting(policy);
        await app.StartAsync();
        return app.GetTestServer();
    }

    private static Dictionary<string, string?> Limits(bool enabled = true) => new()
    {
        ["RateLimiting:General:Enabled"] = enabled.ToString(),
        ["RateLimiting:Auth:PermitLimit"] = "1",
        ["RateLimiting:Register:PermitLimit"] = "1",
        ["RateLimiting:PasswordReset:PermitLimit"] = "1",
        ["RateLimiting:Api:TokenLimit"] = "10",
        ["RateLimiting:Api:QueueLimit"] = "0",
        ["RateLimiting:Api:TokensPerPeriod"] = "1",
        ["RateLimiting:Global:GeneralApiLimit"] = "10",
        ["RateLimiting:Global:PermitLimit"] = "100",
        ["Proxy:SharedSecret"] = Secret,
    };

    [TestCase("AuthPolicy", 1)]
    [TestCase("RefreshPolicy", 60)]
    [TestCase("RegisterPolicy", 1)]
    [TestCase("DemoPolicy", 10)]
    [TestCase("PasswordResetPolicy", 1)]
    [TestCase("ApiPolicy", 10)]
    public async Task OverTheLimit_Is429WithRetryAfter(string policy, int permits)
    {
        using var server = await StartAsync(Limits());
        using var client = server.CreateClient();

        for (var i = 0; i < permits; i++)
            (await client.GetAsync($"/{policy}")).StatusCode.Should().Be(HttpStatusCode.OK);
        var rejected = await client.GetAsync($"/{policy}");

        rejected.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        rejected.Headers.RetryAfter.Should().NotBeNull();
        var body = JsonDocument.Parse(await rejected.Content.ReadAsStringAsync()).RootElement;
        body.GetProperty("success").GetBoolean().Should().BeFalse();
        body.GetProperty("retryAfter").GetInt32().Should().BePositive();
    }

    [Test]
    public async Task GeneralPolicy_QueuesInsteadOfRejecting_SoTheFirstRequestsPass()
    {
        using var server = await StartAsync(Limits());
        using var client = server.CreateClient();

        // Over-limit requests wait in its queue (up to a window) rather than failing straight away
        for (var i = 0; i < 10; i++)
            (await client.GetAsync("/GlobalPolicy")).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Test]
    public async Task Disabled_StillKnowsEveryPolicyName_ButNeverLimits()
    {
        using var server = await StartAsync(Limits(enabled: false));
        using var client = server.CreateClient();

        for (var i = 0; i < 3; i++)
            (await client.GetAsync("/AuthPolicy")).StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
