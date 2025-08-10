using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;
using VoxSpend.Data.Enums;

namespace VoxSpend.Data.Entities
{
    /// <summary>
    /// Represents an Transaction category
    /// </summary>
    public class Category
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string Name { get; set; }

        [StringLength(200)]
        public string Description { get; set; }

        public string Icon { get; set; }

        public string Color { get; set; }

        [StringLength(10)]
        public string Symbol { get; set; } = string.Empty;

        public TransactionType Type { get; set; }

        public bool IsSystem { get; set; }

        /// <summary>
        /// Interest rate or percentage for this category (e.g., for savings, investments)
        /// </summary>
        [Column(TypeName = "decimal(5,4)")]
        public decimal? InterestRate { get; set; }

        public Guid? UserId { get; set; }
        public virtual User? User { get; set; }

        #region Relationships

        /// <summary>
        /// Navigation property for related Transactions
        /// </summary>
        [JsonIgnore]
        public virtual ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();

        /// <summary>
        /// Navigation property for related Budgets
        /// </summary>
        [JsonIgnore]
        public virtual ICollection<Budget> Budgets { get; set; } = new List<Budget>();



        #endregion
    }
}