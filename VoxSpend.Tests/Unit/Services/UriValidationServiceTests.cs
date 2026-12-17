using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using VoxSpend.Core.Services;

namespace VoxSpend.Tests.Unit.Services;

/// <summary>
/// Scenario: Google/Microsoft OAuth only redirects back to the app's own front ends.
/// Uses the real validator (controller tests mock it).
/// </summary>
[TestFixture]
public class UriValidationServiceTests
{
    private static UriValidationService Create(string environment, params string[] hosts)
    {
        var values = new Dictionary<string, string?> { ["ASPNETCORE_ENVIRONMENT"] = environment };
        for (var i = 0; i < hosts.Length; i++)
            values[$"OAuth:AllowedRedirectHosts:{i}"] = hosts[i];

        var configuration = new ConfigurationBuilder().AddInMemoryCollection(values).Build();
        return new UriValidationService(configuration, NullLogger<UriValidationService>.Instance);
    }

    [TestCase("https://app.example.com/login")]
    [TestCase("https://demo.example.com/login?next=%2Fdashboard")]
    public void Production_AllowsConfiguredHttpsFrontends(string uri)
    {
        // Regression: the "//" suspicious-pattern check used to match every "https://" URI
        Create("Production", "app.example.com", "demo.example.com")
            .IsValidRedirectUri(uri, "Google").Should().BeTrue();
    }

    [TestCase("https://evil.com/login")]                   // unknown host
    [TestCase("https://app.example.com.evil.com/login")]   // look-alike host
    [TestCase("http://app.example.com/login")]             // plain http in production
    [TestCase("https://app.example.com//evil.com")]        // protocol-relative path trick
    [TestCase("https://app.example.com/login?u=javascript:alert(1)")]
    [TestCase("javascript:alert(1)")]
    [TestCase("")]
    [TestCase("not a uri")]
    public void Production_RejectsUnsafeRedirects(string uri)
    {
        Create("Production", "app.example.com")
            .IsValidRedirectUri(uri, "Google").Should().BeFalse();
    }

    [Test]
    public void Development_AllowsLocalViteDevServer()
    {
        Create("Development", "localhost")
            .IsValidRedirectUri("http://localhost:5173/login", "Microsoft").Should().BeTrue();
    }

    [Test]
    public void Development_RejectsUnlistedLocalPort()
    {
        Create("Development", "localhost")
            .IsValidRedirectUri("http://localhost:6666/login", "Microsoft").Should().BeFalse();
    }
}
