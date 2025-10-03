using AutoMapper;
using SapMiddleware.DTO;
using SapMiddleware.Repositories;

namespace SapMiddleware.Services
{
    public class NotificationService
    {
        private readonly NotificationRepository _notificationRepository;
        private readonly IMapper _mapper;
    

        public NotificationService(NotificationRepository notificationRepository, IMapper mapper)
        {
            _notificationRepository = notificationRepository;
            _mapper = mapper;
        }

        public async Task<NotificationDto> GetNotificationHeaderSetAsync()
        {
            var sapNotificationHeaderSet = await _notificationRepository.GetNotificationHeaderSetDtoAsync();
            return _mapper.Map<NotificationDto>(sapNotificationHeaderSet);
        }
    }
}
