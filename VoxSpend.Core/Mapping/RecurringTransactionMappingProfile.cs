using AutoMapper;
using VoxSpend.Core.Dtos;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;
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

        // Create DTO to Entity mapping
        CreateMap<CreateRecurringTransactionDto, RecurringTransaction>()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.UserId, opt => opt.Ignore())
            .ForMember(dest => dest.Category, opt => opt.Ignore())
            .ForMember(dest => dest.Account, opt => opt.Ignore())
            .ForMember(dest => dest.Executions, opt => opt.Ignore())
            .ForMember(dest => dest.Status, opt => opt.MapFrom(src => 
                src.IsEnabled ? RecurringTransactionStatus.Active : RecurringTransactionStatus.Paused))
            .ForMember(dest => dest.LastExecutedDate, opt => opt.Ignore())
            .ForMember(dest => dest.NextExecutionDate, opt => opt.Ignore())
            .ForMember(dest => dest.ExecutionCount, opt => opt.MapFrom(src => 0))
            .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
            .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore())
            .ForMember(dest => dest.StartDate, opt =>
                opt.MapFrom(src => src.StartDate.ToUniversalTime()));

        // Update DTO to Entity mapping
        CreateMap<UpdateRecurringTransactionDto, RecurringTransaction>()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.UserId, opt => opt.Ignore())
            .ForMember(dest => dest.Category, opt => opt.Ignore())
            .ForMember(dest => dest.Account, opt => opt.Ignore())
            .ForMember(dest => dest.Executions, opt => opt.Ignore())
            .ForMember(dest => dest.StartDate, opt => opt.Ignore()) // Don't allow updating start date
            .ForMember(dest => dest.LastExecutedDate, opt => opt.Ignore())
            .ForMember(dest => dest.NextExecutionDate, opt => opt.Ignore())
            .ForMember(dest => dest.ExecutionCount, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
            .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore())
            .ForMember(dest => dest.Status, opt => opt.MapFrom(src => 
                src.IsEnabled ? RecurringTransactionStatus.Active : RecurringTransactionStatus.Paused));
    }
}