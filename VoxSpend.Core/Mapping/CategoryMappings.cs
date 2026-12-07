using VoxSpend.Core.DTOs;
using VoxSpend.Data.Entities;

namespace VoxSpend.Core.Mapping;

public static class CategoryMappings
{
    public static CategoryDto ToDto(this Category category) => new()
    {
        Id = category.Id,
        Name = category.Name,
        Description = category.Description,
        Icon = category.Icon,
        Color = category.Color,
        Symbol = category.Symbol,
        Type = category.Type,
        IsSystem = category.IsSystem
    };

    /// <summary>
    /// Creates a new, unsaved category from client data. Id, owner and IsSystem are deliberately
    /// not taken from the DTO; the caller sets them.
    /// </summary>
    public static Category ToEntity(this CategoryDto dto) => new()
    {
        Name = dto.Name,
        Description = dto.Description,
        Icon = dto.Icon,
        Color = dto.Color,
        Symbol = dto.Symbol,
        Type = dto.Type
    };

    /// <summary>
    /// Returns a copy of <paramref name="dto"/> with per-user usage counts and <see cref="CategoryDto.TypeLocked"/>
    /// filled in, leaving the source instance (e.g. a cached list entry) untouched.
    /// </summary>
    public static CategoryDto WithUsage(
        this CategoryDto dto,
        int transactionCount,
        int recurringTransactionCount,
        int budgetCount = 0) => new()
    {
        Id = dto.Id,
        Name = dto.Name,
        Description = dto.Description,
        Icon = dto.Icon,
        Color = dto.Color,
        Symbol = dto.Symbol,
        Type = dto.Type,
        IsSystem = dto.IsSystem,
        TransactionCount = transactionCount,
        RecurringTransactionCount = recurringTransactionCount,
        BudgetCount = budgetCount,
        TypeLocked = transactionCount + recurringTransactionCount + budgetCount > 0
    };
}
