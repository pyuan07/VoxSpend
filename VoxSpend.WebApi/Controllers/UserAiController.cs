using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using VoxSpend.Core.DTOs;
using VoxSpend.Core.Interfaces.AI;

namespace VoxSpend.WebApi.Controllers
{
    /// <summary>
    /// The signed-in user's own AI provider keys. Keys are write-only: responses carry only the last
    /// characters (<c>keyHint</c>), never the key.
    /// </summary>
    [Route("api/user/ai")]
    public class UserAiController : BaseController
    {
        private readonly IUserAiService _userAi;

        public UserAiController(IUserAiService userAi)
        {
            _userAi = userAi ?? throw new ArgumentNullException(nameof(userAi));
        }

        /// <summary>Saved keys, the supported providers, and whether the built-in AI can be used.</summary>
        [HttpGet]
        public async Task<IActionResult> GetSettings()
        {
            try
            {
                return SuccessResponse(await _userAi.GetSettingsAsync(GetCurrentUserId()));
            }
            catch (Exception ex)
            {
                return HandleException(ex, "Error loading AI settings");
            }
        }

        /// <summary>Checks the key with one tiny request to the provider, then saves it encrypted.</summary>
        [HttpPut("keys/{provider}")]
        [EnableRateLimiting("ApiPolicy")]
        public async Task<IActionResult> SaveKey(string provider, [FromBody] SaveUserAiKeyDto request)
        {
            try
            {
                var saved = await _userAi.SaveKeyAsync(GetCurrentUserId(), provider, request);
                return SuccessResponse(saved, "API key saved");
            }
            catch (Exception ex)
            {
                return HandleException(ex, "Error saving AI key");
            }
        }

        [HttpDelete("keys/{provider}")]
        public async Task<IActionResult> DeleteKey(string provider)
        {
            try
            {
                return await _userAi.DeleteKeyAsync(GetCurrentUserId(), provider)
                    ? SuccessResponse("API key removed")
                    : NotFoundResponse("No saved key for this provider");
            }
            catch (Exception ex)
            {
                return HandleException(ex, "Error removing AI key");
            }
        }

        [HttpPost("keys/{provider}/default")]
        public async Task<IActionResult> SetDefault(string provider)
        {
            try
            {
                return await _userAi.SetDefaultAsync(GetCurrentUserId(), provider)
                    ? SuccessResponse("Default AI provider updated")
                    : NotFoundResponse("No saved key for this provider");
            }
            catch (Exception ex)
            {
                return HandleException(ex, "Error updating default AI provider");
            }
        }
    }
}
