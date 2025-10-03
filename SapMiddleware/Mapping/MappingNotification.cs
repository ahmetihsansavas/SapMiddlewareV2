using AutoMapper;
using SapMiddleware.DTO;

namespace SapMiddleware.Mapping
{
    public class MappingNotification : Profile
    {
        public MappingNotification()
        {
            CreateMap<NotificationSapDto, NotificationDto>()
                .ForMember(dest => dest.NotifNo, opt => opt.MapFrom(src => src.NotifNo))
                .ForMember(dest => dest.NotifText, opt => opt.MapFrom(src => src.NotifText));
        }
    }
}
