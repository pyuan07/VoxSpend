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
        public string Email { get; set; }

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
        /// Last login timestamp
        /// </summary>
        public DateTimeOffset? LastLogin { get; set; }

        public DateTimeOffset CreatedAt { get; set; }

        /// <summary>
        /// ID from external authentication provider (e.g., Google, Facebook)
        /// </summary>
        [StringLength(100)]
        public string? ExternalId { get; set; }

        /// <summary>
        /// Name of the external authentication provider (e.g., "Google", "Facebook")
        /// </summary>
        [StringLength(50)]
        public string? ExternalProvider { get; set; }

        #region Relationships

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