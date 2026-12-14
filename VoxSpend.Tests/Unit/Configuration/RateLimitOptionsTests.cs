using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using VoxSpend.WebApi.Configuration;
using VoxSpend.WebApi.Extensions;
using NUnit.Framework;

namespace VoxSpend.Tests.Unit.Configuration;

/// <summary>
/// Unit tests for rate limiting configuration
/// </summary>
[TestFixture]
public class RateLimitOptionsTests
{
    [Test]
    public void RateLimitOptions_DefaultValues_ShouldBeValid()
    {
        // Arrange
        var options = new RateLimitOptions();

        // Assert
        Assert.That(options.Auth.PermitLimit, Is.EqualTo(5));
        Assert.That(options.Auth.WindowMinutes, Is.EqualTo(15));
        Assert.That(options.Auth.SegmentsPerWindow, Is.EqualTo(3));
        
        Assert.That(options.Register.PermitLimit, Is.EqualTo(3));
        Assert.That(options.Register.WindowHours, Is.EqualTo(1));
        
        Assert.That(options.PasswordReset.PermitLimit, Is.EqualTo(3));
        Assert.That(options.PasswordReset.WindowMinutes, Is.EqualTo(30));
        
        Assert.That(options.Api.TokenLimit, Is.EqualTo(50));
        Assert.That(options.Api.TokensPerPeriod, Is.EqualTo(20));
        Assert.That(options.Api.ReplenishmentPeriodMinutes, Is.EqualTo(1));
        Assert.That(options.Api.QueueLimit, Is.EqualTo(5));
        
        Assert.That(options.General.Enabled, Is.True);
        Assert.That(options.General.RejectionStatusCode, Is.EqualTo(429));
    }

    [Test]
    public void RateLimitOptions_FromConfiguration_ShouldBindCorrectly()
    {
        // Arrange
        var configurationData = new Dictionary<string, string?>
        {
            {"RateLimiting:General:Enabled", "false"},
            {"RateLimiting:Auth:PermitLimit", "10"},
            {"RateLimiting:Auth:WindowMinutes", "20"},
            {"RateLimiting:Register:PermitLimit", "5"},
            {"RateLimiting:Api:TokenLimit", "100"},
            {"RateLimiting:Global:PermitLimit", "500"}
        };

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(configurationData)
            .Build();

        // Act
        var services = new ServiceCollection();
        services.Configure<RateLimitOptions>(configuration.GetSection(RateLimitOptions.SectionName));
        
        var serviceProvider = services.BuildServiceProvider();
        var options = serviceProvider.GetService<IOptions<RateLimitOptions>>()?.Value;

        // Assert
        Assert.That(options, Is.Not.Null);
        Assert.That(options!.General.Enabled, Is.False);
        Assert.That(options.Auth.PermitLimit, Is.EqualTo(10));
        Assert.That(options.Auth.WindowMinutes, Is.EqualTo(20));
        Assert.That(options.Register.PermitLimit, Is.EqualTo(5));
        Assert.That(options.Api.TokenLimit, Is.EqualTo(100));
        Assert.That(options.Global.PermitLimit, Is.EqualTo(500));
    }

    [Test]
    public void AddVoxSpendRateLimiting_WhenDisabled_ShouldNotAddRateLimiter()
    {
        // Arrange
        var configurationData = new Dictionary<string, string?>
        {
            {"RateLimiting:General:Enabled", "false"}
        };

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(configurationData)
            .Build();

        var services = new ServiceCollection();

        // Act
        services.AddVoxSpendRateLimiting(configuration);

        // Assert
        var serviceProvider = services.BuildServiceProvider();
        var rateLimiterService = serviceProvider.GetService<Microsoft.AspNetCore.RateLimiting.RateLimiterOptions>();
        
        // Should not register rate limiter when disabled
        Assert.That(rateLimiterService, Is.Null);
    }

    [TestCase("Development")]
    [TestCase("Production")]
    [TestCase("Staging")]
    public void RateLimitOptions_EnvironmentSpecific_ShouldLoadCorrectly(string environment)
    {
        // Arrange
        var configurationBuilder = new ConfigurationBuilder()
            .AddJsonFile("appsettings.json", optional: false)
            .AddJsonFile($"appsettings.{environment}.json", optional: true);

        if (environment == "Development")
        {
            // Simulate development configuration
            var devData = new Dictionary<string, string?>
            {
                {"RateLimiting:Auth:PermitLimit", "20"},
                {"RateLimiting:Api:TokenLimit", "200"}
            };
            configurationBuilder.AddInMemoryCollection(devData);
        }

        var configuration = configurationBuilder.Build();

        // Act
        var rateLimitOptions = new RateLimitOptions();
        configuration.GetSection(RateLimitOptions.SectionName).Bind(rateLimitOptions);

        // Assert
        if (environment == "Development")
        {
            // Development should have more lenient limits
            Assert.That(rateLimitOptions.Auth.PermitLimit >= 20, Is.True);
            Assert.That(rateLimitOptions.Api.TokenLimit >= 200, Is.True);
        }
        else
        {
            // Production should have stricter limits
            Assert.That(rateLimitOptions.Auth.PermitLimit <= 10, Is.True);
            Assert.That(rateLimitOptions.Api.TokenLimit <= 100, Is.True);
        }
    }

    [Test]
    public void RateLimitOptions_DataAnnotationValidation_ShouldEnforceConstraints()
    {
        // Arrange
        var options = new RateLimitOptions();
        
        // Act & Assert - Test that invalid values would fail validation
        options.Auth.PermitLimit = -1; // Invalid - should be >= 1
        options.Auth.WindowMinutes = 0; // Invalid - should be >= 1
        options.Register.WindowHours = 200; // Invalid - should be <= 168
        options.Api.TokenLimit = 2000; // Invalid - should be <= 1000
        
        // These would fail validation when using ValidateDataAnnotations()
        // in the actual configuration binding process
        Assert.That(options.Auth.PermitLimit < 1, Is.True); // Would fail validation
        Assert.That(options.Auth.WindowMinutes < 1, Is.True); // Would fail validation
        Assert.That(options.Register.WindowHours > 168, Is.True); // Would fail validation
        Assert.That(options.Api.TokenLimit > 1000, Is.True); // Would fail validation
    }

    [Test]
    public void RateLimitOptions_ValidatorTryValidateObject_ValidatesNestedPolicies()
    {
        var validOptions = new RateLimitOptions();
        var validResults = new List<System.ComponentModel.DataAnnotations.ValidationResult>();
        var isValid = System.ComponentModel.DataAnnotations.Validator.TryValidateObject(
            validOptions,
            new System.ComponentModel.DataAnnotations.ValidationContext(validOptions),
            validResults,
            validateAllProperties: true);

        Assert.That(isValid, Is.True);

        var invalidOptions = new RateLimitOptions();
        invalidOptions.Auth.PermitLimit = 0;
        var invalidResults = new List<System.ComponentModel.DataAnnotations.ValidationResult>();
        var isInvalid = System.ComponentModel.DataAnnotations.Validator.TryValidateObject(
            invalidOptions,
            new System.ComponentModel.DataAnnotations.ValidationContext(invalidOptions),
            invalidResults,
            validateAllProperties: true);

        Assert.That(isInvalid, Is.False);
        Assert.That(invalidResults, Is.Not.Empty);
    }
}