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
        IsSystem = category.IsSystem,
        TransactionCount = category.Transactions?.Count ?? 0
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
}
