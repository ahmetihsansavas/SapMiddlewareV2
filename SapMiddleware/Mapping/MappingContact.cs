using AutoMapper;
using SapMiddleware.DTO;

namespace SapMiddleware.Mapping
{
    public class MappingContact : Profile
    {
        public MappingContact()
        {
            CreateMap<ContactSapDto, ContactDto>()
                .ForMember(dest => dest.Index, opt => opt.MapFrom(src => src.Index))
                .ForMember(dest => dest.Adres, opt => opt.MapFrom(src => src.Address))
                .ForMember(dest => dest.Phone, opt => opt.MapFrom(src => src.TelNumber));
        }
    }
}
