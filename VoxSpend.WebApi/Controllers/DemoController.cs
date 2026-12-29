using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using VoxSpend.Core.Services;
using VoxSpend.Core.Services.Demo;
using VoxSpend.Data.Enums;
using VoxSpend.WebApi.Infrastructure;
using VoxSpend.WebApi.Models.Common;
using VoxSpend.WebApi.Models.Responses;

namespace VoxSpend.WebApi.Controllers
{
    [Route("api/auth/demo")]
    public class DemoController : BaseAuthController
    {
        private readonly IDemoService _demoService;

        public DemoController(IDemoService demoService, IUriValidationService uriValidationService)
            : base(uriValidationService)
        {
            _demoService = demoService ?? throw new ArgumentNullException(nameof(demoService));
        }

        /// <summary>
        /// Sign in to a new temporary account with sample data; no registration needed
        /// </summary>
        [HttpPost]
        [RequireClientHeader]
        [AllowAnonymous]
        [EnableRateLimiting("DemoPolicy")]
        public async Task<IActionResult> Start([FromBody] StartDemoRequest request)
        {
            var (token, refreshToken) = await _demoService.StartAsync(request.Currency, request.Language);
            SetRefreshTokenCookie(refreshToken);
            return Ok(ApiResponse<AuthResponse>.IsSuccess(new AuthResponse { Token = token, RefreshToken = null }, "Demo started"));
        }
    }

    public class StartDemoRequest
    {
        /// <summary>The visitor's likely currency; one without sample amounts falls back to US dollars</summary>
        public CurrencyCode Currency { get; set; } = CurrencyCode.USD;

        /// <summary>App language ("en", "cn", "tw")</summary>
        public string? Language { get; set; }
    }
}
