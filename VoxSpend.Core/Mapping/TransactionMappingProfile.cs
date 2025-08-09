using AutoMapper;
using VoxSpend.Core.DTOs;
using VoxSpend.Data.Entities;
using VoxSpend.WebApi.Mapping;

namespace VoxSpend.Core.Mapping
{
    /// <summary>
    /// AutoMapper profile for Transaction-related mappings in the Core layer
    /// </summary>
    public class TransactionMappingProfile : BaseMappingProfile
    {
        /// <summary>
        /// Initializes the mapping configuration for Transactions
        /// </summary>
        public TransactionMappingProfile()
        {
            CreateMap<Transaction, TransactionDto>()
               .ForMember(dest => dest.Currency, opt =>
                   opt.MapFrom(src => src.Currency.ToString()))
               .ForMember(dest => dest.CategoryName, opt =>
                   opt.MapFrom(src => src.Category.Name))
               .ForMember(dest => dest.CategoryIcon, opt =>
                   opt.MapFrom(src => src.Category.Icon))
               .ForMember(dest => dest.CategoryColor, opt =>
                   opt.MapFrom(src => src.Category.Color))
               .ForMember(dest => dest.CategorySymbol, opt =>
                   opt.MapFrom(src => src.Category.Symbol));

            CreateMap<CreateTransactionDto, Transaction>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.UserId, opt => opt.Ignore())
                .ForMember(dest => dest.Category, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.TransactionDate, opt => 
                    opt.MapFrom(src => src.TransactionDate.ToUniversalTime()));
        }
    }
} 