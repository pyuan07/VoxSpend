using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using VoxSpend.Core.DTOs;
using VoxSpend.Data.Entities;
using VoxSpend.WebApi.Mapping;

namespace VoxSpend.Core.Mapping
{
    public class UserMappingProfile : BaseMappingProfile
    {
        public UserMappingProfile()
        {
            // User mappings
            CreateMap<User, UserDto>()
                    .ForMember(dest => dest.DefaultCurrency, opt =>
                        opt.MapFrom(src => src.DefaultCurrency.ToString()));

            CreateMap<RegisterUserDto, User>()
                .ForMember(dest => dest.PasswordHash, opt => opt.Ignore())
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.LastLogin, opt => opt.Ignore())
                .ForMember(dest => dest.IsEmailVerified, opt => opt.Ignore())
                .ForMember(dest => dest.Transactions, opt => opt.Ignore());
        }
        
    }
}
