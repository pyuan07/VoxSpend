using System;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace VoxSpend.Core.Dtos
{
    /// <summary>
    /// Data transfer object for Budget entity
    /// </summary>
    public class BudgetDto
    {
        public int Id { get; set; }
        public Guid UserId { get; set; }
        public int? CategoryId { get; set; }
        public string? CategoryName { get; set; }
        public string? CategoryIcon { get; set; }
        public string? CategoryColor { get; set; }
        public decimal Amount { get; set; }
        public string Period { get; set; } = "Monthly";
        public DateTime StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public bool IsActive { get; set; } = true;
        public string? Notes { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
        public DateTimeOffset UpdatedAt { get; set; }

        // Calculated fields
        public decimal SpentAmount { get; set; }
        public decimal RemainingAmount { get; set; }
        public decimal SpentPercentage { get; set; }
    }

    /// <summary>
    /// DTO for creating a new budget
    /// </summary>
    public class CreateBudgetDto
    {
        public int? CategoryId { get; set; }
        
        [Required]
        [Range(0.01, double.MaxValue, ErrorMessage = "Amount must be greater than 0")]
        public decimal Amount { get; set; }
        
        [Required]
        [StringLength(20)]
        public string Period { get; set; } = "Monthly";
        
        [Required]
        public DateTime StartDate { get; set; }
        
        public DateTime? EndDate { get; set; }
        
        [StringLength(500)]
        public string? Notes { get; set; }
    }

    /// <summary>
    /// DTO for updating an existing budget
    /// </summary>
    public class UpdateBudgetDto
    {
        public int? CategoryId { get; set; }
        
        [Required]
        [Range(0.01, double.MaxValue, ErrorMessage = "Amount must be greater than 0")]
        public decimal Amount { get; set; }
        
        [Required]
        [StringLength(20)]
        public string Period { get; set; } = "Monthly";
        
        [Required]
        public DateTime StartDate { get; set; }
        
        public DateTime? EndDate { get; set; }
        
        public bool IsActive { get; set; } = true;
        
        [StringLength(500)]
        public string? Notes { get; set; }
    }

    /// <summary>
    /// DTO for budget filters
    /// </summary>
    public class BudgetFilterDto
    {
        public int? CategoryId { get; set; }
        public string? Period { get; set; }
        public bool? IsActive { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public string SortBy { get; set; } = "StartDate";
        public bool SortDescending { get; set; } = true;
    }
}