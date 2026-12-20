using System.Net;
using VoxSpend.Core.Exceptions;

namespace VoxSpend.WebApi.Infrastructure;

/// <summary>
/// Single source of truth for turning an exception into an HTTP status and a client-safe error.
/// Used by both <c>ExceptionHandlingMiddleware</c> (uncaught exceptions) and
/// <c>BaseController.HandleException</c> (exceptions caught in actions), so the same failure
/// produces the same response no matter where it is handled.
/// </summary>
public static class ExceptionMapper
{
    public const string InternalErrorCode = "INTERNAL_SERVER_ERROR";

    public sealed record MappedError(
        HttpStatusCode StatusCode,
        string Message,
        string? ErrorCode,
        IReadOnlyList<string>? ValidationErrors = null);

    /// <param name="fallbackMessage">Message for unexpected exceptions; their own message is never exposed.</param>
    public static MappedError Map(Exception exception, string fallbackMessage = "An unexpected error occurred. Please try again later.")
    {
        return exception switch
        {
            // Domain exceptions carry client-facing messages and error codes
            ValidationException ex => new(HttpStatusCode.BadRequest, ex.Message, ex.ErrorCode,
                ex.ValidationErrors.Count > 0 ? ex.ValidationErrors : null),
            EntityNotFoundException ex => new(HttpStatusCode.NotFound, ex.Message, ex.ErrorCode),
            ConcurrentRefreshException ex => new(HttpStatusCode.Conflict, ex.Message, ex.ErrorCode),
            AiDailyLimitExceededException ex => new(HttpStatusCode.TooManyRequests, ex.Message, ex.ErrorCode),
            UnauthorizedException ex => new(HttpStatusCode.Unauthorized, ex.Message, ex.ErrorCode),
            DomainException ex => new(HttpStatusCode.BadRequest, ex.Message, ex.ErrorCode),

            // Framework exceptions the services deliberately throw with user-facing messages
            UnauthorizedAccessException ex => new(HttpStatusCode.Unauthorized, ex.Message, null),
            ArgumentException ex => new(HttpStatusCode.BadRequest, ex.Message, null),
            InvalidOperationException ex => new(HttpStatusCode.BadRequest, ex.Message, null),
            KeyNotFoundException ex => new(HttpStatusCode.NotFound, ex.Message, null),
            TimeoutException => new(HttpStatusCode.GatewayTimeout, "The operation timed out. Please try again.", null),

            // Anything else may carry SQL, paths or stack context: log it, never echo it
            _ => new(HttpStatusCode.InternalServerError, fallbackMessage, InternalErrorCode)
        };
    }
}
