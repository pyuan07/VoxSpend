using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Configuration.Json;
using Microsoft.Extensions.Configuration.Memory;
using NUnit.Framework;
using VoxSpend.Core.Configuration;
using VoxSpend.WebApi.Extensions;

namespace VoxSpend.Tests.Unit.Configuration;

[TestFixture]
public class ConfigurationHelpersTests
{
    [TestCase(null, false)]
    [TestCase("", false)]
    [TestCase("   ", false)]
    [TestCase("PLACEHOLDER_KEY", false)]
    [TestCase("  placeholder-key", false)]
    [TestCase("${OPENAI_API_KEY}", false)]
    [TestCase("sk-real-key", true)]
    public void IsUsable_RejectsUnsetAndPlaceholderValues(string? value, bool expected)
    {
        ConfigurationPlaceholder.IsUsable(value).Should().Be(expected);
    }

    [Test]
    public void UsableOrNull_TrimsUsableValuesAndNullsPlaceholders()
    {
        ConfigurationPlaceholder.UsableOrNull("  key  ").Should().Be("key");
        ConfigurationPlaceholder.UsableOrNull("PLACEHOLDER").Should().BeNull();
    }

    [Test]
    public void GetProductionOrigins_NormalizesSkipsPlaceholdersAndAddsFrontendUrl()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Cors:AllowedOrigins:0"] = "https://app.example.com/",
                ["Cors:AllowedOrigins:1"] = "${EXTRA_ORIGIN}",
                ["Cors:AllowedOrigins:2"] = "HTTPS://APP.EXAMPLE.COM",
                ["FRONTEND_URL"] = "https://web.example.com/login?x=1",
            })
            .Build();

        CorsExtensions.GetProductionOrigins(config)
            .Should().Equal("https://app.example.com", "https://web.example.com");
    }

    [Test]
    public void GetProductionOrigins_WithNothingConfigured_IsEmpty()
    {
        CorsExtensions.GetProductionOrigins(new ConfigurationBuilder().Build()).Should().BeEmpty();
    }

    [Test]
    public void AddLocalSettingsFile_GoesAfterAppSettingsAndBeforeEnvironmentVariables()
    {
        var configuration = new ConfigurationManager();
        IConfigurationBuilder builder = configuration;
        builder.Sources.Clear();
        builder.Add(new JsonConfigurationSource { Path = "appsettings.json", Optional = true });
        builder.Add(new JsonConfigurationSource { Path = "appsettings.Development.json", Optional = true });
        builder.Add(new JsonConfigurationSource { Path = "secrets.json", Optional = true });
        builder.Add(new MemoryConfigurationSource());

        configuration.AddLocalSettingsFile();

        builder.Sources.Select(s => (s as JsonConfigurationSource)?.Path ?? s.GetType().Name)
            .Should().Equal("appsettings.json", "appsettings.Development.json", "appsettings.Local.json",
                "secrets.json", nameof(MemoryConfigurationSource));
    }
}
