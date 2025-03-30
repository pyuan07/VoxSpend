using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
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

        public TransactionType Type { get; set; }

        public bool IsSystem { get; set; }

        public Guid? UserId { get; set; }
        public virtual User? User { get; set; }

        #region Relationships

        /// <summary>
        /// Navigation property for related Transactions
        /// </summary>
        [JsonIgnore]
        public virtual ICollection<Transaction> Transactions { get; set; }

        #endregion
    }
}