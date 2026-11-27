using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using VoxSpend.Data.Enums;

namespace VoxSpend.Core.DTOs
{
    /// <summary>
    /// Data transfer object for User entity
    /// </summary>
    public class UserDto
    {
        public Guid Id { get; set; }
        public string Email { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public bool IsEmailVerified { get; set; }
        public string DefaultCurrency { get; set; } = "USD";
        public string DefaultLanguage { get; set; } = "en";
        /// <summary>Voice recognition language ("en", "cn", "tw"); null = server default</summary>
        public string? VoiceLanguage { get; set; }
        /// <summary>False until the user finishes or skips the first-run onboarding</summary>
        public bool OnboardingCompleted { get; set; }
        public DateTimeOffset? LastLogin { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
        /// <summary>OAuth providers linked to the account, sorted (e.g. "Google", "Microsoft")</summary>
        public List<string> LinkedProviders { get; set; } = new();
        /// <summary>False for OAuth-only accounts: they have no password to change</summary>
        public bool HasPassword { get; set; }
    }

    /// <summary>
    /// DTO for user registration
    /// </summary>
    public class RegisterUserDto
    {
        public required string Email { get; set; }
        public required string Username { get; set; }
        public required string Password { get; set; }
        public required string ConfirmPassword { get; set; }
        public CurrencyCode DefaultCurrency { get; set; }
    }

    /// <summary>
    /// DTO for user login
    /// </summary>
    public class LoginUserDto
    {
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public bool RememberMe { get; set; } = false;
    }

    /// <summary>
    /// DTO for updating user profile
    /// </summary>
    public class UpdateUserDto
    {
        public string DefaultCurrency { get; set; } = string.Empty;
        public string DefaultLanguage { get; set; } = "en";
        /// <summary>Voice recognition language ("en", "cn", "tw", or "auto" for the server default); null leaves it unchanged</summary>
        public string? VoiceLanguage { get; set; }
    }

    /// <summary>
    /// DTO for changing password
    /// </summary>
    public class ChangePasswordDto
    {
        public string CurrentPassword { get; set; } = string.Empty;
        public string NewPassword { get; set; } = string.Empty;
        public string ConfirmNewPassword { get; set; } = string.Empty;
    }
}
