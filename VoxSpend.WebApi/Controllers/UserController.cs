using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using VoxSpend.Core.DTOs;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Services.OAuth;
using VoxSpend.Data.Enums;
using VoxSpend.WebApi.Models.Common;
using VoxSpend.WebApi.Models.Requests;

namespace VoxSpend.WebApi.Controllers
{
    public class UserController : BaseController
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
            try
            {
                var userId = GetCurrentUserId();
                var user = await _userService.GetUserByIdAsync(userId);

                if (user == null)
                {
                    return NotFoundResponse("User not found");
                }

                var linkedProviders = user.ExternalLogins?
                    .Select(l => l.Provider)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
                    .ToList() ?? new List<string>();

                var userDto = new UserDto
                {
                    Id = user.Id,
                    Email = user.Email,
                    Username = user.Username,
                    IsEmailVerified = user.IsEmailVerified,
                    DefaultCurrency = user.DefaultCurrency.ToString(),
                    DefaultLanguage = user.DefaultLanguage,
                    VoiceLanguage = user.VoiceLanguage,
                    OnboardingCompleted = user.OnboardingCompletedAt != null,
                    LastLogin = user.LastLogin,
                    CreatedAt = user.CreatedAt,
                    LinkedProviders = linkedProviders,
                    HasPassword = OAuthAccountResolver.HasUsablePassword(user.PasswordHash)
                };

                return SuccessResponse(userDto);
            }
            catch (Exception ex)
            {
                return HandleException(ex, "Error retrieving user profile");
            }
        }

        /// <summary>
        /// Update user preferences
        /// </summary>
        [HttpPut("preferences")]
        public async Task<IActionResult> UpdatePreferences([FromBody] UpdateUserDto updateUserDto)
        {
            try
            {
                if (!ModelState.IsValid)
                    return ValidationErrorResponse();

                var userId = GetCurrentUserId();

                // Validate and parse currency code
                if (!Enum.TryParse<CurrencyCode>(updateUserDto.DefaultCurrency, out var currencyCode))
                {
                    return ErrorResponse("Invalid currency code");
                }
                if (!_availableLanguages.Select(x => x.Code).Contains(updateUserDto.DefaultLanguage))
                {
                    return ErrorResponse("Language not supported");
                }

                var result = await _userService.UpdateUserProfileAsync(
                    userId,
                    currencyCode,
                    updateUserDto.DefaultLanguage,
                    updateUserDto.VoiceLanguage);

                return SuccessResponse("User preferences updated successfully");
            }
            catch (Exception ex)
            {
                return HandleException(ex, "Error updating user preferences");
            }
        }

        /// <summary>
        /// Marks the first-run onboarding as finished (or skipped). Safe to call more than once.
        /// </summary>
        [HttpPost("onboarding/complete")]
        public async Task<IActionResult> CompleteOnboarding()
        {
            try
            {
                await _userService.CompleteOnboardingAsync(GetCurrentUserId());
                return SuccessResponse("Onboarding completed");
            }
            catch (Exception ex)
            {
                return HandleException(ex, "Error completing onboarding");
            }
        }

        /// <summary>
        /// Get available languages
        /// </summary>
        [HttpGet("languages")]
        public IActionResult GetSupportedLanguages()
        {
            return SuccessResponse(_availableLanguages);
        }
    }

    public class Language
    {
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
    }
}