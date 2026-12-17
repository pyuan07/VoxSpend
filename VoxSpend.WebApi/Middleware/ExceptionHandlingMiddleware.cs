using System.Net;
using System.Text.Json;
using VoxSpend.WebApi.Extensions;
using VoxSpend.WebApi.Infrastructure;
using VoxSpend.WebApi.Models.Common;

namespace VoxSpend.WebApi.Middleware
{
    /// <summary>
    /// Middleware for handling exceptions globally
    /// </summary>
    public class ExceptionHandlingMiddleware
    {
        private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

        private readonly RequestDelegate _next;
        private readonly ILogger<ExceptionHandlingMiddleware> _logger;

        public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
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
            catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
            {
                // The client went away; there is nobody to respond to and nothing to log as an error
            }
            catch (Exception ex) when (!context.Response.HasStarted)
            {
                var error = ExceptionMapper.Map(ex);
                if (error.StatusCode == HttpStatusCode.InternalServerError)
                {
                    _logger.LogError(ex, "An unhandled exception occurred");
                }
                else if (_logger.IsEnabled(LogLevel.Debug))
                {
                    _logger.LogDebug("Request rejected with {StatusCode} ({ExceptionType})",
                        (int)error.StatusCode, ex.GetType().Name);
                }

                await HandleExceptionAsync(context, error);
            }
        }

        private static async Task HandleExceptionAsync(HttpContext context, ExceptionMapper.MappedError error)
        {
            // Response.Clear() drops every header: keep the CORS ones, or the browser hides the error from the SPA
            var preservedHeaders = context.Response.Headers
                .Where(header => IsCorsHeader(header.Key))
                .ToList();

            context.Response.Clear();
            foreach (var header in preservedHeaders)
            {
                context.Response.Headers[header.Key] = header.Value;
            }
            HttpPipelineExtensions.ApplySecurityHeaders(context);

            context.Response.StatusCode = (int)error.StatusCode;
            context.Response.ContentType = "application/json";

            var body = ApiResponse.IsError(error.Message, error.ErrorCode, error.ValidationErrors);
            await context.Response.WriteAsync(JsonSerializer.Serialize(body, JsonOptions), context.RequestAborted);
        }

        private static bool IsCorsHeader(string name) =>
            name.StartsWith("Access-Control-", StringComparison.OrdinalIgnoreCase)
            || string.Equals(name, "Vary", StringComparison.OrdinalIgnoreCase);
    }
}