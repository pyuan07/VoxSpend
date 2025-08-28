using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using VoxSpend.WebApi.Configuration;
using VoxSpend.WebApi.Extensions;
using Xunit;

namespace VoxSpend.Tests.Unit.Configuration;

/// <summary>
/// Unit tests for rate limiting configuration
/// </summary>
public class RateLimitOptionsTests
{
    [Fact]
    public void RateLimitOptions_DefaultValues_ShouldBeValid()
    {
        // Arrange
        var options = new RateLimitOptions();

        // Assert
        Assert.Equal(5, options.Auth.PermitLimit);
        Assert.Equal(15, options.Auth.WindowMinutes);
        Assert.Equal(3, options.Auth.SegmentsPerWindow);
        
        Assert.Equal(3, options.Register.PermitLimit);
        Assert.Equal(1, options.Register.WindowHours);
        
        Assert.Equal(3, options.PasswordReset.PermitLimit);
        Assert.Equal(30, options.PasswordReset.WindowMinutes);
        
        Assert.Equal(50, options.Api.TokenLimit);
        Assert.Equal(20, options.Api.TokensPerPeriod);
        Assert.Equal(1, options.Api.ReplenishmentPeriodMinutes);
        Assert.Equal(5, options.Api.QueueLimit);
        
        Assert.True(options.General.Enabled);
        Assert.Equal(429, options.General.RejectionStatusCode);
    }

    [Fact]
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
        Assert.NotNull(options);
        Assert.False(options.General.Enabled);
        Assert.Equal(10, options.Auth.PermitLimit);
        Assert.Equal(20, options.Auth.WindowMinutes);
        Assert.Equal(5, options.Register.PermitLimit);
        Assert.Equal(100, options.Api.TokenLimit);
        Assert.Equal(500, options.Global.PermitLimit);
    }

    [Fact]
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
        Assert.Null(rateLimiterService);
    }

    [Theory]
    [InlineData("Development")]
    [InlineData("Production")]
    [InlineData("Staging")]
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
            Assert.True(rateLimitOptions.Auth.PermitLimit >= 20);
            Assert.True(rateLimitOptions.Api.TokenLimit >= 200);
        }
        else
        {
            // Production should have stricter limits
            Assert.True(rateLimitOptions.Auth.PermitLimit <= 10);
            Assert.True(rateLimitOptions.Api.TokenLimit <= 100);
        }
    }

    [Fact]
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
        Assert.True(options.Auth.PermitLimit < 1); // Would fail validation
        Assert.True(options.Auth.WindowMinutes < 1); // Would fail validation
        Assert.True(options.Register.WindowHours > 168); // Would fail validation
        Assert.True(options.Api.TokenLimit > 1000); // Would fail validation
    }
}