using Microsoft.AspNetCore.Mvc;
using SapMiddleware.DTO;
using SapMiddleware.Services;

namespace SapMiddleware.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class NotificationController : ControllerBase
    {
        private readonly NotificationService _notificationService;

        public NotificationController(NotificationService notificationService)
        {
            _notificationService = notificationService;
        }

        [HttpGet]
        public async Task<IActionResult> GetNotifications()
        {
            NotificationDto notification = new NotificationDto();
            try
            {
                notification = await _notificationService.GetNotificationHeaderSetAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
            }

            return Ok(notification);
        }
    }
}
