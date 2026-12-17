using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using VoxSpend.Core.Interfaces;
using VoxSpend.WebApi.Models.Common;

namespace VoxSpend.WebApi.Controllers
{
    /// <summary>"Ask your data": answers questions about the signed-in user's own records.</summary>
    [EnableRateLimiting("ApiPolicy")]
    public class AssistantController : BaseController
    {
        private readonly IAssistantService _assistant;

        public AssistantController(IAssistantService assistant)
        {
            _assistant = assistant ?? throw new ArgumentNullException(nameof(assistant));
        }

        /// <param name="Question">The question, e.g. "How much did I spend on food this month?"</param>
        /// <param name="TimeZone">The user's IANA time zone (e.g. "Asia/Kuala_Lumpur"), so "this month" means the user's month.</param>
        public record AskRequest(string? Question, string? TimeZone);

        /// <summary>Returns <c>{ answer, data?, chart? }</c>. The AI only runs fixed read-only queries scoped to the caller.</summary>
        [HttpPost("ask")]
        public async Task<IActionResult> Ask([FromBody] AskRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var answer = await _assistant.AskAsync(
                    GetCurrentUserId(), request?.Question ?? string.Empty, request?.TimeZone, cancellationToken);
                return SuccessResponse(answer);
            }
            catch (TimeoutException ex)
            {
                return StatusCode(StatusCodes.Status504GatewayTimeout, ApiResponse<object>.IsError(ex.Message));
            }
            catch (Exception ex)
            {
                return HandleException(ex, "Error answering the question");
            }
        }
    }
}
