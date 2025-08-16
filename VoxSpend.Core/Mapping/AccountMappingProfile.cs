using AutoMapper;
using VoxSpend.Core.DTOs;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;
using VoxSpend.WebApi.Mapping;

namespace VoxSpend.Core.Mapping
{
    /// <summary>
    /// AutoMapper profile for Account-related mappings
    /// </summary>
    public class AccountMappingProfile : BaseMappingProfile
    {
        public AccountMappingProfile()
        {
            // Entity to DTO mappings
            CreateMap<Account, AccountDto>()
                .ForMember(dest => dest.Currency, opt => opt.MapFrom(src => src.Currency.ToString()));

            CreateMap<Account, AccountWithStatsDto>()
                .ForMember(dest => dest.Currency, opt => opt.MapFrom(src => src.Currency.ToString()))
                .ForMember(dest => dest.TransactionCount, opt => opt.MapFrom(src => src.Transactions.Count))
                .ForMember(dest => dest.TotalIncome, opt => opt.MapFrom(src => 
                    src.Transactions.Where(t => t.Type == TransactionType.Income).Sum(t => t.Amount)))
                .ForMember(dest => dest.TotalExpenses, opt => opt.MapFrom(src => 
                    src.Transactions.Where(t => t.Type == TransactionType.Expense).Sum(t => t.Amount)))
                .ForMember(dest => dest.LastTransactionDate, opt => opt.MapFrom(src => 
                    src.Transactions.Any() ? src.Transactions.Max(t => t.TransactionDate) : (DateTimeOffset?)null));

            // DTO to Entity mappings
            CreateMap<CreateAccountDto, Account>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.UserId, opt => opt.Ignore())
                .ForMember(dest => dest.User, opt => opt.Ignore())
                .ForMember(dest => dest.Transactions, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore());

            CreateMap<UpdateAccountDto, Account>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.UserId, opt => opt.Ignore())
                .ForMember(dest => dest.User, opt => opt.Ignore())
                .ForMember(dest => dest.Transactions, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore());
        }
    }
}