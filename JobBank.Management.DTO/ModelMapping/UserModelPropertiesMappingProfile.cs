using AutoMapper;
using JobBank.Management.DTO.Interview;
using JobBank.Models.Identity;

namespace JobBank.Management.DTO.ModelMapping
{
    public class UserModelPropertiesMappingProfile : Profile
    {
        public UserModelPropertiesMappingProfile()
        {
            CreateMap<JobBankUser, UserModelPropertiesDTO>()
                .ForMember(dest => dest.UserId, opt => opt.MapFrom(src => src.Id));
        }
    }
}
