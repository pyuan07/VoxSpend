using VoxSpend.Core.DTOs;
using VoxSpend.Data.Entities;

namespace VoxSpend.Core.Mapping;

public static class TagMappings
{
    public static TagDto ToDto(this Tag tag) => new()
    {
        Id = tag.Id,
        Name = tag.Name,
        Description = tag.Description,
        Color = tag.Color,
        CreatedAt = tag.CreatedAt,
        UpdatedAt = tag.UpdatedAt
    };

    /// <summary>Owner (UserId) is set by the caller.</summary>
    public static Tag ToEntity(this CreateTagDto dto) => new()
    {
        Name = dto.Name,
        Description = dto.Description,
        Color = dto.Color
    };
}
