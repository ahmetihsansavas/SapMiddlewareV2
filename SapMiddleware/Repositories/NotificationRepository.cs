using SapMiddleware.DTO;
using System.Text.Json;

namespace SapMiddleware.Repositories
{
    public class NotificationRepository
    {
        private readonly IHttpClientFactory _httpClientFactory;

        public NotificationRepository(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        public async Task<NotificationSapDto> GetNotificationHeaderSetDtoAsync()
        {
            var client = _httpClientFactory.CreateClient("SapOData");
            var sapUrl = "ZCP_NOTIFICATION_SRV/NotificationHeaderSet?sap-client=100&$skip=0&$top=100";
            var response = await client.GetAsync(sapUrl);
            if (!response.IsSuccessStatusCode)
            {
                throw new Exception($"SAP Error: {response.StatusCode}");
            }

            var json = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);

            return JsonSerializer.Deserialize<NotificationSapDto>(doc);
        }
    }
}
