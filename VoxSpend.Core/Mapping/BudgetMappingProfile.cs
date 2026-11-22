using AutoMapper;
using VoxSpend.Core.Dtos;
using VoxSpend.Data.Entities;

namespace VoxSpend.Core.Mapping
{
    /// <summary>
    /// AutoMapper profile for Budget-related mappings
    /// </summary>
    public class BudgetMappingProfile : Profile
    {
        public BudgetMappingProfile()
        {
            CreateMap<Budget, BudgetDto>()
                .ForMember(dest => dest.CategoryId, opt =>
                    opt.MapFrom(src => src.CategoryId ?? 0))
                .ForMember(dest => dest.CategoryName, opt =>
                    opt.MapFrom(src => src.Category != null ? src.Category.Name : null))
                .ForMember(dest => dest.CategoryIcon, opt =>
                    opt.MapFrom(src => src.Category != null ? src.Category.Icon : null))
                .ForMember(dest => dest.CategoryColor, opt =>
                    opt.MapFrom(src => src.Category != null ? src.Category.Color : null));
        }
    }
}
