using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Net;
using System.Security.Claims;
using VoxSpend.WebApi.Infrastructure;
using VoxSpend.WebApi.Models.Common;

namespace VoxSpend.WebApi.Controllers
{
    /// <summary>
    /// Base controller with common functionality for authenticated controllers
    /// </summary>
    [ApiController]
    [Authorize]
    [EnableRateLimiting("ApiPolicy")]
    [Route("api/[controller]")]
    public abstract class BaseController : ControllerBase
    {
        /// <summary>
        /// Gets the current authenticated user's ID
        /// </summary>
        /// <returns>Current user's GUID</returns>
        /// <exception cref="UnauthorizedAccessException">Thrown when user is not authenticated</exception>
        protected Guid GetCurrentUserId()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim))
            {
                throw new UnauthorizedAccessException("User is not authenticated");
            }

            if (!Guid.TryParse(userIdClaim, out var userId))
            {
                throw new UnauthorizedAccessException("Invalid user identifier");
            }

            return userId;
        }

        /// <summary>
        /// Gets the current authenticated user's ID as a nullable Guid
        /// </summary>
        /// <returns>Current user's GUID or null if not authenticated</returns>
        protected Guid? GetCurrentUserIdOrNull()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim))
            {
                return null;
            }

            return Guid.TryParse(userIdClaim, out var userId) ? userId : null;
        }

        /// <summary>
        /// Creates a standardized success response
        /// </summary>
        /// <typeparam name="T">Type of the data</typeparam>
        /// <param name="data">Response data</param>
        /// <param name="message">Success message</param>
        /// <returns>Success API response</returns>
        protected IActionResult SuccessResponse<T>(T data, string message = "Operation completed successfully")
        {
            return Ok(ApiResponse<T>.IsSuccess(data, message));
        }

        /// <summary>
        /// Creates a standardized success response without data
        /// </summary>
        /// <param name="message">Success message</param>
        /// <returns>Success API response</returns>
        protected IActionResult SuccessResponse(string message = "Operation completed successfully")
        {
            return Ok(ApiResponse.IsSuccess(message));
        }

        /// <summary>
        /// Creates a standardized error response
        /// </summary>
        /// <param name="message">Error message</param>
        /// <param name="validationErrors">Optional validation errors</param>
        /// <returns>Error API response</returns>
        protected IActionResult ErrorResponse(string message, IEnumerable<string>? validationErrors = null)
        {
            return BadRequest(ApiResponse<object>.IsError(message, validationErrors: validationErrors));
        }

        /// <summary>
        /// Creates a standardized validation error response from ModelState
        /// </summary>
        /// <returns>Validation error API response</returns>
        protected IActionResult ValidationErrorResponse()
        {
            var errors = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .ToList();

            return ErrorResponse("Invalid model state", errors);
        }

        /// <summary>
        /// Creates a standardized not found response
        /// </summary>
        /// <param name="message">Not found message</param>
        /// <returns>Not found API response</returns>
        protected IActionResult NotFoundResponse(string message = "Resource not found")
        {
            return NotFound(ApiResponse<object>.IsError(message));
        }

        /// <summary>
        /// Creates a standardized unauthorized response
        /// </summary>
        /// <param name="message">Unauthorized message</param>
        /// <returns>Unauthorized API response</returns>
        protected IActionResult UnauthorizedResponse(string message = "Unauthorized access")
        {
            return Unauthorized(ApiResponse<object>.IsError(message));
        }

        /// <summary>
        /// Handles common exceptions and returns appropriate responses
        /// </summary>
        /// <param name="exception">The exception to handle</param>
        /// <param name="defaultMessage">Default error message if none specified</param>
        /// <returns>Error API response</returns>
        protected ActionResult HandleException(Exception exception, string defaultMessage = "An error occurred")
        {
            if (exception is OperationCanceledException && HttpContext?.RequestAborted.IsCancellationRequested == true)
            {
                // Let ExceptionHandlingMiddleware handle client disconnects without logging a 500 error
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception).Throw();
            }

            var error = ExceptionMapper.Map(exception, defaultMessage);

            if (error.StatusCode == HttpStatusCode.InternalServerError)
            {
                // The action swallowed this exception, so it must be logged here or it is lost
                HttpContext?.RequestServices?.GetService<ILogger<BaseController>>()
                    ?.LogError(exception, "Unhandled error in {Action}: {DefaultMessage}",
                        ControllerContext?.ActionDescriptor?.DisplayName, defaultMessage);
            }

            return StatusCode((int)error.StatusCode,
                ApiResponse<object>.IsError(error.Message, error.ErrorCode, error.ValidationErrors));
        }
    }
}