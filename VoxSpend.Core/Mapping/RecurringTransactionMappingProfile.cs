using AutoMapper;
using VoxSpend.Core.Dtos;
using VoxSpend.Data.Entities;
using VoxSpend.WebApi.Mapping;

namespace VoxSpend.Core.Mapping;

/// <summary>
/// AutoMapper profile for RecurringTransaction mappings
/// </summary>
public class RecurringTransactionMappingProfile : BaseMappingProfile
{
    /// <summary>
    /// Initializes the mapping configuration for RecurringTransactions
    /// </summary>
    public RecurringTransactionMappingProfile()
    {
        // Entity to DTO mappings
        CreateMap<RecurringTransaction, RecurringTransactionDto>()
            .ForMember(dest => dest.CategoryName, opt =>
                opt.MapFrom(src => src.Category != null ? src.Category.Name : null))
            .ForMember(dest => dest.CategoryIcon, opt =>
                opt.MapFrom(src => src.Category != null ? src.Category.Icon : string.Empty))
            .ForMember(dest => dest.CategoryColor, opt =>
                opt.MapFrom(src => src.Category != null ? src.Category.Color : string.Empty))
            .ForMember(dest => dest.CategorySymbol, opt =>
                opt.MapFrom(src => src.Category != null ? src.Category.Symbol : string.Empty))
            .ForMember(dest => dest.AccountName, opt =>
                opt.MapFrom(src => src.Account != null ? src.Account.Name : null));

        // Create/update DTOs are applied by RecurringTransactionService, which also
        // normalizes dates to the rule's time zone, so there are no DTO-to-entity maps here.
    }
}