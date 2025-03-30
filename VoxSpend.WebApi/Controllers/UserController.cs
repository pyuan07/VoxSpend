using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using VoxSpend.Core.DTOs;
using VoxSpend.Core.Interfaces;
using VoxSpend.Data.Enums;
using VoxSpend.WebApi.Models.Common;
using VoxSpend.WebApi.Models.Requests;

namespace VoxSpend.WebApi.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/[controller]")]
    public class UserController : ControllerBase
    {
        private readonly IUserService _userService;
        private readonly HashSet<Language> _availableLanguages;

        public UserController(IUserService userService, IConfiguration configuration)
        {
            _userService = userService ?? throw new ArgumentNullException(nameof(userService));
            _availableLanguages = configuration.GetSection("SupportedLanguages")
                                    .Get<List<Language>>() is { Count: > 0 } languages
                                    ? new HashSet<Language>(languages)
                                    : new HashSet<Language>();
        }

        /// <summary>
        /// Get current user profile
        /// </summary>
        [HttpGet("profile")]
        public async Task<IActionResult> GetProfile()
        {
            var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? string.Empty);
            var user = await _userService.GetUserByIdAsync(userId);

            if (user == null)
            {
                return NotFound(ApiResponse.IsError("User not found"));
            }

            var userDto = new UserDto
            {
                Id = user.Id,
                Email = user.Email,
                Username = user.Username,
                IsEmailVerified = user.IsEmailVerified,
                DefaultCurrency = user.DefaultCurrency.ToString(),
                DefaultLanguage = user.DefaultLanguage,
                LastLogin = user.LastLogin,
                CreatedAt = user.CreatedAt
            };

            return Ok(ApiResponse<UserDto>.IsSuccess(userDto));
        }

        /// <summary>
        /// Update user preferences
        /// </summary>
        [HttpPut("preferences")]
        public async Task<IActionResult> UpdatePreferences([FromBody] UpdateUserDto updateUserDto)
        {
            var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? string.Empty);

            // Validate and parse currency code
            if (!Enum.TryParse<CurrencyCode>(updateUserDto.DefaultCurrency, out var currencyCode))
            {
                return BadRequest(ApiResponse.IsError("Invalid currency code"));
            }
            if (!_availableLanguages.Select(x=>x.Code).Contains(updateUserDto.DefaultLanguage))
            {
                return BadRequest(ApiResponse.IsError("Language not supported"));
            }

            try
            {
                var result = await _userService.UpdateUserProfileAsync(
                    userId,
                    currencyCode,
                    updateUserDto.DefaultLanguage);

                return Ok(ApiResponse.IsSuccess("User preferences updated successfully"));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse.IsError(ex.Message));
            }
        }

        //get available languages
        [HttpGet("languages")]
        public IActionResult GetSupportedLanguages()
        {
            return Ok(ApiResponse<object>.IsSuccess(_availableLanguages));
        }
    }

    public class Language
    {
        public string Code { get; set; }
        public string Name { get; set; }
    }
}