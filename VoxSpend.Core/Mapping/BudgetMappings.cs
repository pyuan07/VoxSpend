using VoxSpend.Core.Dtos;
using VoxSpend.Data.Entities;

namespace VoxSpend.Core.Mapping;

public static class BudgetMappings
{
    /// <summary>Spent/remaining figures are left at zero; BudgetService fills them in.</summary>
    public static BudgetDto ToDto(this Budget budget) => new()
    {
        Id = budget.Id,
        UserId = budget.UserId,
        CategoryId = budget.CategoryId,
        CategoryName = budget.Category?.Name,
        CategoryIcon = budget.Category?.Icon,
        CategoryColor = budget.Category?.Color,
        Amount = budget.Amount,
        Period = budget.Period,
        StartDate = budget.StartDate,
        EndDate = budget.EndDate,
        IsActive = budget.IsActive,
        Notes = budget.Notes,
        CreatedAt = budget.CreatedAt,
        UpdatedAt = budget.UpdatedAt
    };

    /// <summary>Owner (UserId) is set by the caller.</summary>
    public static Budget ToEntity(this CreateBudgetDto dto) => new()
    {
        CategoryId = dto.CategoryId,
        Amount = dto.Amount,
        Period = dto.Period,
        StartDate = dto.StartDate,
        EndDate = dto.EndDate,
        Notes = dto.Notes
    };

    public static void ApplyTo(this UpdateBudgetDto dto, Budget budget)
    {
        budget.CategoryId = dto.CategoryId;
        budget.Amount = dto.Amount;
        budget.Period = dto.Period;
        budget.StartDate = dto.StartDate;
        budget.EndDate = dto.EndDate;
        budget.IsActive = dto.IsActive;
        budget.Notes = dto.Notes;
    }
}
