using AutoMapper;
using VoxSpend.Core.DTOs;
using VoxSpend.Data.Entities;
using VoxSpend.WebApi.Mapping;

namespace VoxSpend.Core.Mapping
{
    /// <summary>
    /// AutoMapper profile for Category-related mappings
    /// </summary>
    public class CategoryMappingProfile : BaseMappingProfile
    {
        /// <summary>
        /// Initializes the mapping configuration for Categories
        /// </summary>
        public CategoryMappingProfile()
        {
            CreateMap<Category, CategoryDto>()
                .ForMember(dest => dest.TransactionCount, opt => 
                    opt.MapFrom(src => src.Transactions != null ? src.Transactions.Count : 0))
                .ForMember(dest => dest.Type, opt => 
                    opt.MapFrom(src => src.Type));

            CreateMap<CreateCategoryDto, Category>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.UserId, opt => opt.Ignore())
                .ForMember(dest => dest.User, opt => opt.Ignore())
                .ForMember(dest => dest.Transactions, opt => opt.Ignore())
                .ForMember(dest => dest.IsSystem, opt => opt.MapFrom(src => false));

            CreateMap<UpdateCategoryDto, Category>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.UserId, opt => opt.Ignore())
                .ForMember(dest => dest.User, opt => opt.Ignore())
                .ForMember(dest => dest.Transactions, opt => opt.Ignore())
                .ForMember(dest => dest.IsSystem, opt => opt.Ignore());

            CreateMap<CategoryDto, Category>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.UserId, opt => opt.Ignore())
                .ForMember(dest => dest.User, opt => opt.Ignore())
                .ForMember(dest => dest.Transactions, opt => opt.Ignore())
                .ForMember(dest => dest.IsSystem, opt => opt.MapFrom(src => false));
        }
    }
} 