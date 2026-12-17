using VoxSpend.Core.DTOs;
using VoxSpend.Data.Entities;

namespace VoxSpend.Core.Mapping;

public static class BudgetMappings
{
    public static BudgetDto ToDto(this Budget budget) => new()
    {
        Id = budget.Id,
        CategoryId = budget.CategoryId ?? 0,
        CategoryName = budget.Category?.Name,
        CategoryIcon = budget.Category?.Icon,
        CategoryColor = budget.Category?.Color,
        Amount = budget.Amount,
        Notes = budget.Notes,
        CreatedAt = budget.CreatedAt,
        UpdatedAt = budget.UpdatedAt
    };
}
