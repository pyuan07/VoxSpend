using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using VoxSpend.Data.Enums;

namespace VoxSpend.Data.Entities
{
    public class User
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        [EmailAddress]
        [StringLength(100)]
        public string Email { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public required string Username { get; set; }

        [Required]
        public required string PasswordHash { get; set; }

        /// <summary>
        /// Whether the user's email has been verified
        /// </summary>
        public bool IsEmailVerified { get; set; } = false;

        public CurrencyCode DefaultCurrency { get; set; } = CurrencyCode.USD;

        /// <summary>
        /// Default language for user interface and content
        /// </summary>
        public string DefaultLanguage { get; set; } = "en";

        /// <summary>
        /// Language for voice recognition (an app code from SpeechLanguages: "en", "cn", "tw").
        /// Null means the server's VoiceSettings:DefaultLanguage.
        /// </summary>
        public string? VoiceLanguage { get; set; }

        /// <summary>
        /// When the user finished (or skipped) the first-run onboarding. Null shows the onboarding.
        /// </summary>
        public DateTimeOffset? OnboardingCompletedAt { get; set; }

        /// <summary>
        /// Last login timestamp
        /// </summary>
        public DateTimeOffset? LastLogin { get; set; }

        public DateTimeOffset CreatedAt { get; set; }

        #region Relationships

        /// <summary>
        /// External OAuth provider identities linked to this user
        /// </summary>
        public virtual ICollection<UserExternalLogin> ExternalLogins { get; set; } = new List<UserExternalLogin>();

        /// <summary>
        /// The user's own AI provider API keys (encrypted)
        /// </summary>
        public virtual ICollection<UserAiCredential> AiCredentials { get; set; } = new List<UserAiCredential>();

        /// <summary>
        /// Navigation property for user's Transactions
        /// </summary>
        public virtual ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();

        /// <summary>
        /// Navigation property for user's Budgets
        /// </summary>
        public virtual ICollection<Budget> Budgets { get; set; } = new List<Budget>();

        /// <summary>
        /// Navigation property for user's Accounts
        /// </summary>
        public virtual ICollection<Account> Accounts { get; set; } = new List<Account>();

        #endregion
    }
}