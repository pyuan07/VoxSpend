using System.Net;
using System.Text.Json;
using VoxSpend.WebApi.Models.Common;

namespace VoxSpend.WebApi.Middleware;

public class GlobalExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionHandlingMiddleware> _logger;

    public GlobalExceptionHandlingMiddleware(RequestDelegate next, ILogger<GlobalExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unhandled exception occurred");
            await HandleExceptionAsync(context, ex);
        }
    }

    private static async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        context.Response.ContentType = "application/json";

        var response = exception switch
        {
            UnauthorizedAccessException => new ApiResponse<object>
            {
                Success = false,
                Message = exception.Message,
                Data = null
            },
            ArgumentException argEx => new ApiResponse<object>
            {
                Success = false,
                Message = argEx.Message,
                Data = null
            },
            ArgumentNullException argNullEx => new ApiResponse<object>
            {
                Success = false,
                Message = argNullEx.Message,
                Data = null
            },
            InvalidOperationException invOpEx => new ApiResponse<object>
            {
                Success = false,
                Message = invOpEx.Message,
                Data = null
            },
            FileNotFoundException => new ApiResponse<object>
            {
                Success = false,
                Message = "The requested resource was not found",
                Data = null
            },
            DirectoryNotFoundException => new ApiResponse<object>
            {
                Success = false,
                Message = "The requested directory was not found",
                Data = null
            },
            TimeoutException => new ApiResponse<object>
            {
                Success = false,
                Message = "The operation timed out. Please try again",
                Data = null
            },
            TaskCanceledException => new ApiResponse<object>
            {
                Success = false,
                Message = "The operation was cancelled",
                Data = null
            },
            NotSupportedException notSupported => new ApiResponse<object>
            {
                Success = false,
                Message = notSupported.Message,
                Data = null
            },
            FormatException formatEx => new ApiResponse<object>
            {
                Success = false,
                Message = $"Invalid format: {formatEx.Message}",
                Data = null
            },
            _ => new ApiResponse<object>
            {
                Success = false,
                Message = "An internal server error occurred",
                Data = null
            }
        };

        context.Response.StatusCode = exception switch
        {
            UnauthorizedAccessException => (int)HttpStatusCode.Unauthorized,
            ArgumentException => (int)HttpStatusCode.BadRequest,
            ArgumentNullException => (int)HttpStatusCode.BadRequest,
            InvalidOperationException => (int)HttpStatusCode.BadRequest,
            FileNotFoundException => (int)HttpStatusCode.NotFound,
            DirectoryNotFoundException => (int)HttpStatusCode.NotFound,
            TimeoutException => (int)HttpStatusCode.RequestTimeout,
            TaskCanceledException => (int)HttpStatusCode.RequestTimeout,
            NotSupportedException => (int)HttpStatusCode.BadRequest,
            FormatException => (int)HttpStatusCode.BadRequest,
            _ => (int)HttpStatusCode.InternalServerError
        };

        var jsonResponse = JsonSerializer.Serialize(response, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false
        });

        await context.Response.WriteAsync(jsonResponse);
    }
}