using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VoxSpend.WebApi.Models.Common;
using VoxSpend.WebApi.Services;

namespace VoxSpend.WebApi.Controllers;

/// <summary>
/// Controller for rate limiting monitoring and configuration
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class RateLimitController : ControllerBase
{
    private readonly IRateLimitMonitoringService _rateLimitMonitoringService;
    private readonly ILogger<RateLimitController> _logger;

    public RateLimitController(
        IRateLimitMonitoringService rateLimitMonitoringService,
        ILogger<RateLimitController> logger)
    {
        _rateLimitMonitoringService = rateLimitMonitoringService;
        _logger = logger;
    }

    /// <summary>
    /// Gets current rate limiting statistics (Admin only)
    /// </summary>
    [HttpGet("statistics")]
    [Authorize] // Add admin role check in production
    public async Task<IActionResult> GetStatistics()
    {
        try
        {
            var statistics = await _rateLimitMonitoringService.GetStatisticsAsync();
            return Ok(ApiResponse<object>.IsSuccess(statistics, "Rate limiting statistics retrieved successfully"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving rate limiting statistics");
            return StatusCode(500, ApiResponse.IsError("Failed to retrieve statistics"));
        }
    }

    /// <summary>
    /// Gets current rate limiting configuration summary (Admin only)
    /// </summary>
    [HttpGet("configuration")]
    [Authorize] // Add admin role check in production
    public IActionResult GetConfiguration()
    {
        try
        {
            var configuration = _rateLimitMonitoringService.GetConfigurationSummary();
            return Ok(ApiResponse<object>.IsSuccess(configuration, "Rate limiting configuration retrieved successfully"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving rate limiting configuration");
            return StatusCode(500, ApiResponse.IsError("Failed to retrieve configuration"));
        }
    }

    /// <summary>
    /// Health check endpoint for rate limiting system
    /// </summary>
    [HttpGet("health")]
    [AllowAnonymous]
    public IActionResult HealthCheck()
    {
        try
        {
            var configuration = _rateLimitMonitoringService.GetConfigurationSummary();
            
            var health = new
            {
                Status = configuration.Enabled ? "Enabled" : "Disabled",
                PoliciesCount = configuration.Policies.Count,
                LastUpdated = configuration.LastUpdated,
                Message = configuration.Enabled 
                    ? "Rate limiting is active and protecting your API" 
                    : "Rate limiting is disabled"
            };

            return Ok(ApiResponse<object>.IsSuccess(health, "Rate limiting health check completed"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during rate limiting health check");
            return StatusCode(500, ApiResponse.IsError("Rate limiting health check failed"));
        }
    }
}