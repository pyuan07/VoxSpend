using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;
using VoxSpend.Data.Enums;

namespace VoxSpend.Data.Entities;

/// <summary>
/// Represents a financial account (bank account, credit card, cash, etc.)
/// </summary>
public class Account
{
    [Key]
    public int Id { get; set; }

    [Required]
    public Guid UserId { get; set; }

    [Required]
    [StringLength(100)]
    public required string Name { get; set; }

    [StringLength(200)]
    public string? Description { get; set; }

    [Required]
    public AccountType Type { get; set; }

    [Required]
    [Column(TypeName = "decimal(18,2)")]
    public decimal Balance { get; set; } = 0;

    [Required]
    [StringLength(3)]
    public CurrencyCode Currency { get; set; }


    /// <summary>
    /// Icon name for the account (e.g., "bank", "credit-card", "cash")
    /// </summary>
    [StringLength(50)]
    public string Icon { get; set; } = "wallet";

    /// <summary>
    /// Color code for the account in hex format
    /// </summary>
    [StringLength(7)]
    public string Color { get; set; } = "#6366f1";

    /// <summary>
    /// Whether the account is currently active
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Whether this is the default account for new transactions
    /// </summary>
    public bool IsDefault { get; set; } = false;


    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    #region Navigation Properties

    /// <summary>
    /// Navigation property to the owning user
    /// </summary>
    [ForeignKey("UserId")]
    [JsonIgnore]
    public virtual User User { get; set; } = null!;

    /// <summary>
    /// Navigation property for related transactions
    /// </summary>
    [JsonIgnore]
    public virtual ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();

    #endregion
}