using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using VoxSpend.Core.Constants;
using VoxSpend.WebApi.Models.Common;

namespace VoxSpend.WebApi.Infrastructure;

/// <summary>
/// CSRF guard for endpoints authenticated only by the refresh-token cookie (refresh, logout).
/// Requires the <see cref="SecurityConstants.Cookies.ClientHeader"/> header, which the SPA's API client
/// always sends. Browsers only let a page add a custom header to a cross-origin request after a CORS
/// preflight, and our CORS policy rejects origins outside the allow-list, so another site cannot make
/// the browser call these endpoints with the user's cookie.
/// </summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
public sealed class RequireClientHeaderAttribute : ActionFilterAttribute
{
    public override void OnActionExecuting(ActionExecutingContext context)
    {
        if (!context.HttpContext.Request.Headers.ContainsKey(SecurityConstants.Cookies.ClientHeader))
        {
            context.Result = new BadRequestObjectResult(
                ApiResponse.IsError($"Missing {SecurityConstants.Cookies.ClientHeader} header", "CLIENT_HEADER_REQUIRED"));
        }
    }
}
