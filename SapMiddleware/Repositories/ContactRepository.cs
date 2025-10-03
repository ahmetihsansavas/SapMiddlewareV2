using SapMiddleware.DTO;
using System.Text.Json;

namespace SapMiddleware.Repositories
{
    public class ContactRepository
    {
        private readonly IHttpClientFactory _httpClientFactory;

        public ContactRepository(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        public async Task<ContactSapDto> GetContactDtoAsync()
        {
            var client = _httpClientFactory.CreateClient("SapOData");
            var sapUrl = "ZCP_CONTACT_DETAILS_SRV/ContactsSet(Index=0,Bukrs='')?sap-client=100&$expand=ContactsToContacts";
            var response = await client.GetAsync(sapUrl);
            if (!response.IsSuccessStatusCode)
            {
                throw new Exception($"SAP Error: {response.StatusCode}");
            }

            var json = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);
            var d = doc.RootElement.GetProperty("d").ToString();

            return JsonSerializer.Deserialize<ContactSapDto>(d);
        }
    }
}
