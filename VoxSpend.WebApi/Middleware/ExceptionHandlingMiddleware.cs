using System.Net;
using System.Text.Json;
using VoxSpend.Core.Exceptions;
using VoxSpend.WebApi.Models.Common;

namespace VoxSpend.WebApi.Middleware
{
    /// <summary>
    /// Middleware for handling exceptions globally
    /// </summary>
    public class ExceptionHandlingMiddleware
    {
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
                EntityNotFoundException ex => 
                    CreateErrorResponse(HttpStatusCode.NotFound, ex.Message, ex.ErrorCode),
                
                ValidationException ex => 
                    CreateErrorResponse(HttpStatusCode.BadRequest, ex.Message, ex.ErrorCode, ex.ValidationErrors),
                
                UnauthorizedException ex => 
                    CreateErrorResponse(HttpStatusCode.Unauthorized, ex.Message, ex.ErrorCode),
                
                DomainException ex => 
                    CreateErrorResponse(HttpStatusCode.BadRequest, ex.Message, ex.ErrorCode),

                Exception ex =>
                    CreateErrorResponse(HttpStatusCode.BadRequest, ex.Message, "INTERNAL_SERVER_ERROR"),

                _ => CreateErrorResponse(HttpStatusCode.InternalServerError, 
                    "An unexpected error occurred. Please try again later.", "INTERNAL_SERVER_ERROR")
            };

            context.Response.StatusCode = (int)response.statusCode;
            await context.Response.WriteAsync(JsonSerializer.Serialize(response.apiResponse));
        }

        private static (HttpStatusCode statusCode, object apiResponse) CreateErrorResponse(
            HttpStatusCode statusCode, 
            string message, 
            string errorCode = null, 
            IEnumerable<string> validationErrors = null)
        {
            var response = ApiResponse.IsError(message, errorCode, validationErrors);
            return (statusCode, response);
        }
    }
} 