using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Net;
using System.Net.Http.Headers;
using System.Runtime;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;

namespace SapMiddleware.Helper
{
    public class DestinationHelper
    {
        private readonly HttpClient _httpClient;
        private readonly JsonElement _uaa;
        private readonly JsonElement _destination;


        public DestinationHelper(HttpClient httpClient, string vcapServicesJson)
        {
            _httpClient = httpClient;
            var vcap = JsonDocument.Parse(vcapServicesJson);
            _uaa = vcap.RootElement.GetProperty("uaa");
            _destination = vcap.RootElement.GetProperty("destination");
        }

        private async Task<string> GetAccessTokenAsync()
        {
            var url = _uaa.GetProperty("url").GetString();
            var clientId = _uaa.GetProperty("clientid").GetString();
            var clientSecret = _uaa.GetProperty("clientsecret").GetString();

            var request = new HttpRequestMessage(HttpMethod.Post, $"{url}/oauth/token");
            request.Content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            {"grant_type", "client_credentials"},
            {"client_id", clientId},
            {"client_secret", clientSecret}
        });

            var response = await _httpClient.SendAsync(request);
            response.EnsureSuccessStatusCode();

            var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            return json.RootElement.GetProperty("access_token").GetString();
        }



        public async Task<string> GetConnectivityTokenAsync()
        {
            //var clientId = "sb-clone0556ac4a46ed44d9af2b4863c54c0f6d!b590428|connectivity!b114511";
            //var clientSecret = "2e3a7d2c-fed9-490b-a724-65de4de4d8be$M8wPGU06Z70lzLHHodc_XW9V3exRRCff6Cjitsb7jh4=";

            var clientId = "sb-clone0556ac4a46ed44d9af2b4863c54c0f6d!b590428|connectivity!b114511";
            var clientSecret = "7161209a-c4bb-4813-b4f6-297e289e6d34$sOkojUpQ9geJbPjwGiLnwWuujyNm0jV30DHfJTqVuaY=";
            var tokenUrl = "https://socar-cp-dev-dbs45lef.authentication.eu10.hana.ondemand.com/oauth/token";

            using var client = new HttpClient();

            var request = new HttpRequestMessage(HttpMethod.Post, tokenUrl);
            request.Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "client_credentials"
            });

            var byteArray = Encoding.ASCII.GetBytes($"{clientId}:{clientSecret}");
            request.Headers.Authorization = new AuthenticationHeaderValue(
                "Basic", Convert.ToBase64String(byteArray));

            var response = await client.SendAsync(request);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);

            return doc.RootElement.GetProperty("access_token").GetString();
        }

        public async Task<HttpClient> GetHttpClientAsync()
        {
            var token = await GetAccessTokenAsync();

            var client = new HttpClient();
            //client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var url = _destination.GetProperty("URL").GetString();
            var proxyType = _destination.GetProperty("ProxyType").GetString();

            var user = "BTP_CPQ";
            var password = "Btc!2345";
            var byteArray = Encoding.ASCII.GetBytes($"{user}:{password}");
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Basic", Convert.ToBase64String(byteArray));

            //client.DefaultRequestHeaders.Add("Authorization", $"Basic {Convert.ToBase64String(byteArray)}");

            // client.DefaultRequestHeaders.Accept.Add(
            //new MediaTypeWithQualityHeaderValue("application/json"));
            client.DefaultRequestHeaders.Accept.Add(
    new MediaTypeWithQualityHeaderValue("application/json"));
            client.DefaultRequestHeaders.Add("sap-client", "100");
            client.DefaultRequestHeaders.Add("SAP-Connectivity-Host", "svt232ccp0101.socar.local:44443");
            // client.BaseAddress = new Uri("https://btp-netcore-sap-middleware-dev2.cfapps.eu10-004.hana.ondemand.com/api/Contact/test");
            if (proxyType == "OnPremise")
            {
                // Connectivity proxy endpoint
                client.BaseAddress = new Uri("http://connectivitynotification.cf.eu10.hana.ondemand.com");

                // client.BaseAddress = new Uri("http://connectivityproxy.internal.cf.eu10-004.hana.ondemand.com:20003");

                //client.BaseAddress = new Uri("http://10.60.16.2:44443");

                var locationId = _destination.GetProperty("CloudConnectorLocationId").GetString();
                client.DefaultRequestHeaders.Add("SAP-Connectivity-SCC-Location_ID", "CP_DEV");

                // Asıl hedef host’u header’da belirtmelisin
                client.DefaultRequestHeaders.Add("SAP-Connectivity-Host", "svt232ccp0101.socar.local:44443");
                //client.DefaultRequestHeaders.Remove("SAP-Connectivity-Host");
                //client.DefaultRequestHeaders.Add("SAP-Connectivity-Host", "svt232ccp0101:44443");

                var connectivityToken = await GetConnectivityTokenAsync();
                client.DefaultRequestHeaders.Add("Proxy-Authorization", $"Bearer {connectivityToken}");
            }
            else
            {
                client.BaseAddress = new Uri(url);
            }

            return client;
        }

      

        public async Task<string> CallSapViaApprouterAsync(string url)
        {
            // 1. Approuter için XSUAA token al
            var clientId = "sb-btc-socar-front!t590428";
            var clientSecret = "699183cf-7750-476b-a0e0-e8db52d7572a$rC8edxT4QGUYcrGSPP9NrZAqTSpDFad90__4O8HjCCY=";
            var tokenUrl = "https://socar-cp-dev-dbs45lef.authentication.eu10.hana.ondemand.com/oauth/token";

            using var tokenClient = new HttpClient();

            var tokenRequest = new HttpRequestMessage(HttpMethod.Post, tokenUrl);
            tokenRequest.Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "client_credentials",
                ["client_id"] = clientId,
                ["client_secret"] = clientSecret
            });

            var tokenResponse = await tokenClient.SendAsync(tokenRequest);
            tokenResponse.EnsureSuccessStatusCode();

            var tokenJson = await tokenResponse.Content.ReadAsStringAsync();
            var token = JsonDocument.Parse(tokenJson).RootElement.GetProperty("access_token").GetString();

            // 2. Approuter üzerinden SAP OData servisine çağrı yap
            using var approuterClient = new HttpClient();
            approuterClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", "YXNhdmFzOlB0a21hYTAwKio=");
            approuterClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            approuterClient.DefaultRequestHeaders.Add("sap-client", "100");
            var approuterUrl = "https://btc-socar-front.cfapps.eu10-004.hana.ondemand.com" + url;

            try
            {
                var response = await approuterClient.GetAsync(approuterUrl);

                if (response.IsSuccessStatusCode)
                {
                    // Başarılı ise token verisini döndürüyoruz
                    var responseContent = await response.Content.ReadAsStringAsync();
                    return responseContent;
                }
                else
                {
                    var error = await response.Content.ReadAsStringAsync();
                    return error;
                }
            }
            catch (HttpRequestException ex)
            {
                // İstek hatasını yakalıyoruz
                return $"HTTP Hatası: {ex.Message}";
            }
        }



        public JObject ConvertSapAtomToODataJson(string xmlString)
        {
            XDocument doc = XDocument.Parse(xmlString);

            // entry tag’lerini seçiyoruz
            var entries = doc.Descendants(XName.Get("entry", "http://www.w3.org/2005/Atom"))
                             .Select(e => {
                                 var content = e.Element(XName.Get("content", "http://www.w3.org/2005/Atom"));
                                 var properties = content?.Element(XName.Get("properties", "http://schemas.microsoft.com/ado/2007/08/dataservices")) ?? new XElement("properties");

                                 // property elementlerini JSON objesine çevir
                                 var jsonObj = new JObject();
                                 foreach (var prop in properties.Elements())
                                 {
                                     string name = prop.Name.LocalName;
                                     string value = prop.Value;
                                     jsonObj[name] = value;
                                 }
                                 return jsonObj;
                             }).ToList();

            // OData JSON formatı
            var result = new JObject
            {
                ["d"] = new JObject
                {
                    ["results"] = new JArray(entries)
                }
            };

            return result;
        }


        public async Task<string> GetHttpClientAsyncNew(string url)
        {
            // 1. VCAP_SERVICES oku
            var vcapServices = Environment.GetEnvironmentVariable("VCAP_SERVICES");
            if (string.IsNullOrEmpty(vcapServices))
            {
                vcapServices = @"
 {
  ""connectivity"": [
    {
      ""binding_guid"": ""7161209a-c4bb-4813-b4f6-297e289e6d34"",
      ""binding_name"": null,
      ""credentials"": {
        ""clientid"": ""sb-clone0556ac4a46ed44d9af2b4863c54c0f6d!b590428|connectivity!b114511"",
        ""clientsecret"": ""7161209a-c4bb-4813-b4f6-297e289e6d34$sOkojUpQ9geJbPjwGiLnwWuujyNm0jV30DHfJTqVuaY="",
        ""credential-type"": ""binding-secret"",
        ""identityzone"": ""socar-cp-dev-dbs45lef"",
        ""onpremise_proxy_host"": ""connectivityproxy.internal.cf.eu10-004.hana.ondemand.com"",
        ""onpremise_proxy_http_port"": ""20003"",
        ""onpremise_proxy_ldap_port"": ""20001"",
        ""onpremise_proxy_port"": ""20003"",
        ""onpremise_proxy_rfc_port"": ""20001"",
        ""onpremise_socks5_proxy_port"": ""20004"",
        ""region_configuration_id"": ""cf-eu10-004"",
        ""tenantid"": ""90fc6982-6771-4098-9b25-4f6dfbeab91b"",
        ""tenantmode"": ""dedicated"",
        ""token-type"": [
          ""xsuaa""
        ],
        ""token_service_domain"": ""authentication.eu10.hana.ondemand.com"",
        ""token_service_url"": ""https://socar-cp-dev-dbs45lef.authentication.eu10.hana.ondemand.com"",
        ""uaadomain"": ""authentication.eu10.hana.ondemand.com"",
        ""url"": ""https://socar-cp-dev-dbs45lef.authentication.eu10.hana.ondemand.com"",
        ""verificationkey"": ""-----BEGIN PUBLIC KEY-----\nMIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEAtyJ6ZgQ5cR+q/op/WZV7\neJNjUaqMZqHjiMQkkSIJPaWlFDEiQJeDRaqZBkv9As2ocuEk9GW8xC4998lD7az2\ncCva7HzLB1FJHtnGnh1LVYmr+JlAr6C28Rt9T0nobYBT3Z21lakIsOT8/je1BOtp\n1n+ttC+bZfw5gTH5eM0cHBv5JqeznFL5ghIOTgGMLyjGO1zbTmPvwUc0nGq1vPwl\nhKB4s/NGGu6lkaM7wuRA+Ue1soNXirtE4/tlxgt+Mw+W1kCToCiw+KPf5/0adsXR\nDd9Ol/nQ6PigdNwPRHC7JinlHrZ/YGNcrD0MuURu+YSblU4YRZaA+tItZ1s7zRza\nGwIDAQAB\n-----END PUBLIC KEY-----"",
        ""xsappname"": ""clone0556ac4a46ed44d9af2b4863c54c0f6d!b590428|connectivity!b114511""
      },
      ""instance_guid"": ""0556ac4a-46ed-44d9-af2b-4863c54c0f6d"",
      ""instance_name"": ""my-connectivity"",
      ""label"": ""connectivity"",
      ""name"": ""my-connectivity"",
      ""plan"": ""lite"",
      ""provider"": null,
      ""syslog_drain_url"": null,
      ""tags"": [
        ""connectivity"",
        ""conn"",
        ""connsvc""
      ],
      ""volume_mounts"": []
    }
  ],
  ""destination"": [
    {
      ""binding_guid"": ""46a9e9d6-f4c1-4437-bf30-92fcde4de08d"",
      ""binding_name"": null,
      ""credentials"": {
        ""clientid"": ""sb-clone47170c58917a431aaeadf92972ba6a53!b590428|destination-xsappname!b404"",
        ""clientsecret"": ""46a9e9d6-f4c1-4437-bf30-92fcde4de08d$DqmA4MhKyyJ6nwk-9PlO5a0N7eBXlj7P0IP6mR4vhEU="",
        ""credential-type"": ""binding-secret"",
        ""identityzone"": ""socar-cp-dev-dbs45lef"",
        ""instanceid"": ""47170c58-917a-431a-aead-f92972ba6a53"",
        ""tenantid"": ""90fc6982-6771-4098-9b25-4f6dfbeab91b"",
        ""tenantmode"": ""dedicated"",
        ""token-type"": [
          ""xsuaa""
        ],
        ""uaadomain"": ""authentication.eu10.hana.ondemand.com"",
        ""uri"": ""https://destination-configuration.cfapps.eu10.hana.ondemand.com"",
        ""url"": ""https://socar-cp-dev-dbs45lef.authentication.eu10.hana.ondemand.com"",
        ""verificationkey"": ""-----BEGIN PUBLIC KEY-----\nMIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEAtyJ6ZgQ5cR+q/op/WZV7\neJNjUaqMZqHjiMQkkSIJPaWlFDEiQJeDRaqZBkv9As2ocuEk9GW8xC4998lD7az2\ncCva7HzLB1FJHtnGnh1LVYmr+JlAr6C28Rt9T0nobYBT3Z21lakIsOT8/je1BOtp\n1n+ttC+bZfw5gTH5eM0cHBv5JqeznFL5ghIOTgGMLyjGO1zbTmPvwUc0nGq1vPwl\nhKB4s/NGGu6lkaM7wuRA+Ue1soNXirtE4/tlxgt+Mw+W1kCToCiw+KPf5/0adsXR\nDd9Ol/nQ6PigdNwPRHC7JinlHrZ/YGNcrD0MuURu+YSblU4YRZaA+tItZ1s7zRza\nGwIDAQAB\n-----END PUBLIC KEY-----"",
        ""xsappname"": ""clone47170c58917a431aaeadf92972ba6a53!b590428|destination-xsappname!b404""
      },
      ""instance_guid"": ""47170c58-917a-431a-aead-f92972ba6a53"",
      ""instance_name"": ""my-destination"",
      ""label"": ""destination"",
      ""name"": ""my-destination"",
      ""plan"": ""lite"",
      ""provider"": null,
      ""syslog_drain_url"": null,
      ""tags"": [
        ""destination"",
        ""conn"",
        ""connsvc""
      ],
      ""volume_mounts"": []
    }
  ],
  ""xsuaa"": [
    {
      ""binding_guid"": ""4f03ebd4-83ba-422e-af7e-b304b67c2c2c"",
      ""binding_name"": null,
      ""credentials"": {
        ""apiurl"": ""https://api.authentication.eu10.hana.ondemand.com"",
        ""clientid"": ""sb-btc-socar-front!t590428"",
        ""clientsecret"": ""4f03ebd4-83ba-422e-af7e-b304b67c2c2c$yyooGRQ9ME_trMqvQpy-I1xgtbt8EiReLo4g6MfiJZk="",
        ""credential-type"": ""binding-secret"",
        ""identityzone"": ""socar-cp-dev-dbs45lef"",
        ""identityzoneid"": ""90fc6982-6771-4098-9b25-4f6dfbeab91b"",
        ""sburl"": ""https://internal-xsuaa.authentication.eu10.hana.ondemand.com"",
        ""serviceInstanceId"": ""eb9172c4-49c3-41e2-96b8-8f90ed29d9c9"",
        ""subaccountid"": ""90fc6982-6771-4098-9b25-4f6dfbeab91b"",
        ""tenantid"": ""90fc6982-6771-4098-9b25-4f6dfbeab91b"",
        ""tenantmode"": ""dedicated"",
        ""uaadomain"": ""authentication.eu10.hana.ondemand.com"",
        ""url"": ""https://socar-cp-dev-dbs45lef.authentication.eu10.hana.ondemand.com"",
        ""verificationkey"": ""-----BEGIN PUBLIC KEY-----\nMIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEAtyJ6ZgQ5cR+q/op/WZV7\neJNjUaqMZqHjiMQkkSIJPaWlFDEiQJeDRaqZBkv9As2ocuEk9GW8xC4998lD7az2\ncCva7HzLB1FJHtnGnh1LVYmr+JlAr6C28Rt9T0nobYBT3Z21lakIsOT8/je1BOtp\n1n+ttC+bZfw5gTH5eM0cHBv5JqeznFL5ghIOTgGMLyjGO1zbTmPvwUc0nGq1vPwl\nhKB4s/NGGu6lkaM7wuRA+Ue1soNXirtE4/tlxgt+Mw+W1kCToCiw+KPf5/0adsXR\nDd9Ol/nQ6PigdNwPRHC7JinlHrZ/YGNcrD0MuURu+YSblU4YRZaA+tItZ1s7zRza\nGwIDAQAB\n-----END PUBLIC KEY-----"",
        ""xsappname"": ""btc-socar-front!t590428"",
        ""zoneid"": ""90fc6982-6771-4098-9b25-4f6dfbeab91b""
      },
      ""instance_guid"": ""eb9172c4-49c3-41e2-96b8-8f90ed29d9c9"",
      ""instance_name"": ""btc-socar-front"",
      ""label"": ""xsuaa"",
      ""name"": ""btc-socar-front"",
      ""plan"": ""application"",
      ""provider"": null,
      ""syslog_drain_url"": null,
      ""tags"": [
        ""xsuaa""
      ],
      ""volume_mounts"": []
    },
    
  ]
}
";
            }

            dynamic services = JObject.Parse(vcapServices);

            // 2. Destination service bilgilerini bul
            var destinationService = services["destination"][0];
            string destClientId = destinationService["credentials"]["clientid"].ToString();
            string destClientSecret = destinationService["credentials"]["clientsecret"].ToString();
            string destTokenUrl = destinationService["credentials"]["url"].ToString() + "/oauth/token";
            string destServiceUrl = destinationService["credentials"]["uri"].ToString();

            // 3. Destination access token al
            using var http = new HttpClient();
            var body = new FormUrlEncodedContent(new[]
            {
        new KeyValuePair<string,string>("grant_type", "client_credentials"),
        new KeyValuePair<string,string>("client_id", destClientId),
        new KeyValuePair<string,string>("client_secret", destClientSecret),
    });

            var tokenResp = await http.PostAsync(destTokenUrl, body);
            var tokenJson = JObject.Parse(await tokenResp.Content.ReadAsStringAsync());
            string destAccessToken = tokenJson["access_token"]!.ToString();

            // 4. Destination config iste
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", destAccessToken);
            var destResp = await http.GetAsync($"{destServiceUrl}/destination-configuration/v1/destinations/CPQ_HTTPS");
            var destJson = JObject.Parse(await destResp.Content.ReadAsStringAsync());

            string targetUrl = destJson["destinationConfiguration"]["URL"]!.ToString();
            string authHeader = destJson["authTokens"]?[0]?["http_header"]["value"]?.ToString();

            // 5. Connectivity service bilgilerini bul
            var connectivityService = services["connectivity"][0];
            string connClientId = connectivityService["credentials"]["clientid"].ToString();
            string connClientSecret = connectivityService["credentials"]["clientsecret"].ToString();
            string connTokenUrl = connectivityService["credentials"]["url"].ToString() + "/oauth/token";
            string connProxyHost = connectivityService["credentials"]["onpremise_proxy_host"].ToString();
            string connProxyPort = connectivityService["credentials"]["onpremise_proxy_http_port"].ToString();

            // 6. Connectivity token al
            var connBody = new FormUrlEncodedContent(new[]
            {
        new KeyValuePair<string,string>("grant_type", "client_credentials"),
        new KeyValuePair<string,string>("client_id", connClientId),
        new KeyValuePair<string,string>("client_secret", connClientSecret),
    });

            var connResp = await GetConnectivityTokenAsyncWithParam(connTokenUrl, connClientId, connClientSecret);
            //var connJson = JObject.Parse(await connResp.Content.ReadAsStringAsync());
            if (connResp != "")
            {
                string connAccessToken = connResp;

                // 7. OnPrem API çağrısı -> connectivity proxy üzerinden
                var handler = new HttpClientHandler
                {
                    Proxy = new WebProxy($"{connProxyHost}:{connProxyPort}", false),
                    UseProxy = true
                };

                using var apiHttp = new HttpClient(handler, true);
                apiHttp.DefaultRequestHeaders.Add("Proxy-Authorization", $"Bearer {connAccessToken}");
                apiHttp.DefaultRequestHeaders.Add("SAP-Connectivity-SCC-Location_ID", "CP_DEV");

                // Asıl hedef host’u header’da belirtmelisin
                apiHttp.DefaultRequestHeaders.Add("SAP-Connectivity-Host", "svt232ccp0101.socar.local:44443");
                // iasUserToken için
                //apiHttp.DefaultRequestHeaders.Add("SAP-Connectivity-UserToken", destAccessToken);

                apiHttp.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                if (!string.IsNullOrEmpty(authHeader))
                {
                    // Eğer destination basic auth veya başka auth dönerse ekle
                    apiHttp.DefaultRequestHeaders.Add("Authorization", authHeader);
                }

                var apiResp = await apiHttp.GetAsync($"{targetUrl}{url}");
                string apiResult = await apiResp.Content.ReadAsStringAsync();

                return apiResult;

                //XDocument doc = XDocument.Parse(apiResult);
                //return JsonConvert.SerializeXNode(doc, Formatting.Indented, true);

                //var xmlString = apiResult;
                //var jsonResult = ConvertSapAtomToODataJson(xmlString);
                //string jsonString = jsonResult.ToString()




            }
            return null;
         
        }


        public async Task<string> GetConnectivityTokenAsyncWithParam(string tokenUrl,string clientId,string clientSecret)
        {
            //var clientId = "sb-clone0556ac4a46ed44d9af2b4863c54c0f6d!b590428|connectivity!b114511";
            //var clientSecret = "7161209a-c4bb-4813-b4f6-297e289e6d34$sOkojUpQ9geJbPjwGiLnwWuujyNm0jV30DHfJTqVuaY=";
            //var tokenUrl = "https://socar-cp-dev-dbs45lef.authentication.eu10.hana.ondemand.com/oauth/token";

            using var client = new HttpClient();

            var request = new HttpRequestMessage(HttpMethod.Post, tokenUrl);
            request.Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "client_credentials"
            });

            var byteArray = Encoding.ASCII.GetBytes($"{clientId}:{clientSecret}");
            request.Headers.Authorization = new AuthenticationHeaderValue(
                "Basic", Convert.ToBase64String(byteArray));

            var response = await client.SendAsync(request);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);

            return doc.RootElement.GetProperty("access_token").GetString();
        }



        public async Task<string> CallSapOdataWithIASAsync(string url, string iasUserToken)
        {
            var vcapServices = Environment.GetEnvironmentVariable("VCAP_SERVICES");
            if (string.IsNullOrEmpty(vcapServices))
            {
                vcapServices = @"
 {
  ""connectivity"": [
    {
      ""binding_guid"": ""7161209a-c4bb-4813-b4f6-297e289e6d34"",
      ""binding_name"": null,
      ""credentials"": {
        ""clientid"": ""sb-clone0556ac4a46ed44d9af2b4863c54c0f6d!b590428|connectivity!b114511"",
        ""clientsecret"": ""7161209a-c4bb-4813-b4f6-297e289e6d34$sOkojUpQ9geJbPjwGiLnwWuujyNm0jV30DHfJTqVuaY="",
        ""credential-type"": ""binding-secret"",
        ""identityzone"": ""socar-cp-dev-dbs45lef"",
        ""onpremise_proxy_host"": ""connectivityproxy.internal.cf.eu10-004.hana.ondemand.com"",
        ""onpremise_proxy_http_port"": ""20003"",
        ""onpremise_proxy_ldap_port"": ""20001"",
        ""onpremise_proxy_port"": ""20003"",
        ""onpremise_proxy_rfc_port"": ""20001"",
        ""onpremise_socks5_proxy_port"": ""20004"",
        ""region_configuration_id"": ""cf-eu10-004"",
        ""tenantid"": ""90fc6982-6771-4098-9b25-4f6dfbeab91b"",
        ""tenantmode"": ""dedicated"",
        ""token-type"": [
          ""xsuaa""
        ],
        ""token_service_domain"": ""authentication.eu10.hana.ondemand.com"",
        ""token_service_url"": ""https://socar-cp-dev-dbs45lef.authentication.eu10.hana.ondemand.com"",
        ""uaadomain"": ""authentication.eu10.hana.ondemand.com"",
        ""url"": ""https://socar-cp-dev-dbs45lef.authentication.eu10.hana.ondemand.com"",
        ""verificationkey"": ""-----BEGIN PUBLIC KEY-----\nMIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEAtyJ6ZgQ5cR+q/op/WZV7\neJNjUaqMZqHjiMQkkSIJPaWlFDEiQJeDRaqZBkv9As2ocuEk9GW8xC4998lD7az2\ncCva7HzLB1FJHtnGnh1LVYmr+JlAr6C28Rt9T0nobYBT3Z21lakIsOT8/je1BOtp\n1n+ttC+bZfw5gTH5eM0cHBv5JqeznFL5ghIOTgGMLyjGO1zbTmPvwUc0nGq1vPwl\nhKB4s/NGGu6lkaM7wuRA+Ue1soNXirtE4/tlxgt+Mw+W1kCToCiw+KPf5/0adsXR\nDd9Ol/nQ6PigdNwPRHC7JinlHrZ/YGNcrD0MuURu+YSblU4YRZaA+tItZ1s7zRza\nGwIDAQAB\n-----END PUBLIC KEY-----"",
        ""xsappname"": ""clone0556ac4a46ed44d9af2b4863c54c0f6d!b590428|connectivity!b114511""
      },
      ""instance_guid"": ""0556ac4a-46ed-44d9-af2b-4863c54c0f6d"",
      ""instance_name"": ""my-connectivity"",
      ""label"": ""connectivity"",
      ""name"": ""my-connectivity"",
      ""plan"": ""lite"",
      ""provider"": null,
      ""syslog_drain_url"": null,
      ""tags"": [
        ""connectivity"",
        ""conn"",
        ""connsvc""
      ],
      ""volume_mounts"": []
    }
  ],
  ""destination"": [
    {
      ""binding_guid"": ""46a9e9d6-f4c1-4437-bf30-92fcde4de08d"",
      ""binding_name"": null,
      ""credentials"": {
        ""clientid"": ""sb-clone47170c58917a431aaeadf92972ba6a53!b590428|destination-xsappname!b404"",
        ""clientsecret"": ""46a9e9d6-f4c1-4437-bf30-92fcde4de08d$DqmA4MhKyyJ6nwk-9PlO5a0N7eBXlj7P0IP6mR4vhEU="",
        ""credential-type"": ""binding-secret"",
        ""identityzone"": ""socar-cp-dev-dbs45lef"",
        ""instanceid"": ""47170c58-917a-431a-aead-f92972ba6a53"",
        ""tenantid"": ""90fc6982-6771-4098-9b25-4f6dfbeab91b"",
        ""tenantmode"": ""dedicated"",
        ""token-type"": [
          ""xsuaa""
        ],
        ""uaadomain"": ""authentication.eu10.hana.ondemand.com"",
        ""uri"": ""https://destination-configuration.cfapps.eu10.hana.ondemand.com"",
        ""url"": ""https://socar-cp-dev-dbs45lef.authentication.eu10.hana.ondemand.com"",
        ""verificationkey"": ""-----BEGIN PUBLIC KEY-----\nMIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEAtyJ6ZgQ5cR+q/op/WZV7\neJNjUaqMZqHjiMQkkSIJPaWlFDEiQJeDRaqZBkv9As2ocuEk9GW8xC4998lD7az2\ncCva7HzLB1FJHtnGnh1LVYmr+JlAr6C28Rt9T0nobYBT3Z21lakIsOT8/je1BOtp\n1n+ttC+bZfw5gTH5eM0cHBv5JqeznFL5ghIOTgGMLyjGO1zbTmPvwUc0nGq1vPwl\nhKB4s/NGGu6lkaM7wuRA+Ue1soNXirtE4/tlxgt+Mw+W1kCToCiw+KPf5/0adsXR\nDd9Ol/nQ6PigdNwPRHC7JinlHrZ/YGNcrD0MuURu+YSblU4YRZaA+tItZ1s7zRza\nGwIDAQAB\n-----END PUBLIC KEY-----"",
        ""xsappname"": ""clone47170c58917a431aaeadf92972ba6a53!b590428|destination-xsappname!b404""
      },
      ""instance_guid"": ""47170c58-917a-431a-aead-f92972ba6a53"",
      ""instance_name"": ""my-destination"",
      ""label"": ""destination"",
      ""name"": ""my-destination"",
      ""plan"": ""lite"",
      ""provider"": null,
      ""syslog_drain_url"": null,
      ""tags"": [
        ""destination"",
        ""conn"",
        ""connsvc""
      ],
      ""volume_mounts"": []
    }
  ],
  ""xsuaa"": [
    {
      ""binding_guid"": ""4f03ebd4-83ba-422e-af7e-b304b67c2c2c"",
      ""binding_name"": null,
      ""credentials"": {
        ""apiurl"": ""https://api.authentication.eu10.hana.ondemand.com"",
        ""clientid"": ""sb-btc-socar-front!t590428"",
        ""clientsecret"": ""4f03ebd4-83ba-422e-af7e-b304b67c2c2c$yyooGRQ9ME_trMqvQpy-I1xgtbt8EiReLo4g6MfiJZk="",
        ""credential-type"": ""binding-secret"",
        ""identityzone"": ""socar-cp-dev-dbs45lef"",
        ""identityzoneid"": ""90fc6982-6771-4098-9b25-4f6dfbeab91b"",
        ""sburl"": ""https://internal-xsuaa.authentication.eu10.hana.ondemand.com"",
        ""serviceInstanceId"": ""eb9172c4-49c3-41e2-96b8-8f90ed29d9c9"",
        ""subaccountid"": ""90fc6982-6771-4098-9b25-4f6dfbeab91b"",
        ""tenantid"": ""90fc6982-6771-4098-9b25-4f6dfbeab91b"",
        ""tenantmode"": ""dedicated"",
        ""uaadomain"": ""authentication.eu10.hana.ondemand.com"",
        ""url"": ""https://socar-cp-dev-dbs45lef.authentication.eu10.hana.ondemand.com"",
        ""verificationkey"": ""-----BEGIN PUBLIC KEY-----\nMIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEAtyJ6ZgQ5cR+q/op/WZV7\neJNjUaqMZqHjiMQkkSIJPaWlFDEiQJeDRaqZBkv9As2ocuEk9GW8xC4998lD7az2\ncCva7HzLB1FJHtnGnh1LVYmr+JlAr6C28Rt9T0nobYBT3Z21lakIsOT8/je1BOtp\n1n+ttC+bZfw5gTH5eM0cHBv5JqeznFL5ghIOTgGMLyjGO1zbTmPvwUc0nGq1vPwl\nhKB4s/NGGu6lkaM7wuRA+Ue1soNXirtE4/tlxgt+Mw+W1kCToCiw+KPf5/0adsXR\nDd9Ol/nQ6PigdNwPRHC7JinlHrZ/YGNcrD0MuURu+YSblU4YRZaA+tItZ1s7zRza\nGwIDAQAB\n-----END PUBLIC KEY-----"",
        ""xsappname"": ""btc-socar-front!t590428"",
        ""zoneid"": ""90fc6982-6771-4098-9b25-4f6dfbeab91b""
      },
      ""instance_guid"": ""eb9172c4-49c3-41e2-96b8-8f90ed29d9c9"",
      ""instance_name"": ""btc-socar-front"",
      ""label"": ""xsuaa"",
      ""name"": ""btc-socar-front"",
      ""plan"": ""application"",
      ""provider"": null,
      ""syslog_drain_url"": null,
      ""tags"": [
        ""xsuaa""
      ],
      ""volume_mounts"": []
    },
    
  ]
}
";
            }

            dynamic services = JObject.Parse(vcapServices);

            // 2️⃣ Destination service bilgilerini bul
            var destinationService = services["destination"][0];
            string destClientId = destinationService["credentials"]["clientid"].ToString();
            string destClientSecret = destinationService["credentials"]["clientsecret"].ToString();
            string destTokenUrl = destinationService["credentials"]["url"].ToString() + "/oauth/token";
            string destServiceUrl = destinationService["credentials"]["uri"].ToString();

            // 3️⃣ Destination access token al (client_credentials)
            using var http = new HttpClient();
            var body = new FormUrlEncodedContent(new[]
            {
        new KeyValuePair<string,string>("grant_type", "client_credentials"),
        new KeyValuePair<string,string>("client_id", destClientId),
        new KeyValuePair<string,string>("client_secret", destClientSecret),
    });
            var tokenResp = await http.PostAsync(destTokenUrl, body);
            var tokenJson = JObject.Parse(await tokenResp.Content.ReadAsStringAsync());
            string destAccessToken = tokenJson["access_token"]!.ToString();

            // 4️⃣ Destination configuration iste
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", destAccessToken);

            var destResp = await http.GetAsync($"{destServiceUrl}/destination-configuration/v1/destinations/CPQ_PP_DENEME");
            var destJson = JObject.Parse(await destResp.Content.ReadAsStringAsync());
            string targetUrl = destJson["destinationConfiguration"]["URL"]!.ToString();
            string authHeader = destJson["authTokens"]?[0]?["http_header"]["value"]?.ToString();

            // 5️⃣ Connectivity service bilgilerini al
            var connectivityService = services["connectivity"][0];
            string connClientId = connectivityService["credentials"]["clientid"].ToString();
            string connClientSecret = connectivityService["credentials"]["clientsecret"].ToString();
            string connTokenUrl = connectivityService["credentials"]["url"].ToString() + "/oauth/token";
            string connProxyHost = connectivityService["credentials"]["onpremise_proxy_host"].ToString();
            string connProxyPort = connectivityService["credentials"]["onpremise_proxy_http_port"].ToString();
        
            // 6️⃣ Connectivity token al
            var connBody = new FormUrlEncodedContent(new[]
            {
        new KeyValuePair<string,string>("grant_type", "client_credentials"),
        new KeyValuePair<string,string>("client_id", connClientId),
        new KeyValuePair<string,string>("client_secret", connClientSecret),
    });
            //var connResp = await http.PostAsync(connTokenUrl, connBody);
            //var connJson = JObject.Parse(await connResp.Content.ReadAsStringAsync());
            //string connAccessToken = connJson["access_token"].ToString();

            var connResp = await GetConnectivityTokenAsyncWithParam(connTokenUrl, connClientId, connClientSecret);
            //var connJson = JObject.Parse(await connResp.Content.ReadAsStringAsync());
            if (connResp != "")
            {

                // 7️⃣ OnPrem API çağrısı -> connectivity proxy üzerinden
                var handler = new HttpClientHandler
                {
                    Proxy = new WebProxy($"http://{connProxyHost}:{connProxyPort}", false),
                    UseProxy = true
                };

                using var apiHttp = new HttpClient(handler, true);

                // Proxy ve SCC header’ları
                apiHttp.DefaultRequestHeaders.Add("Proxy-Authorization", $"Bearer {connResp}");
                apiHttp.DefaultRequestHeaders.Add("SAP-Connectivity-SCC-Location_ID", "CP_DEV");

                // SAP backend host
                apiHttp.DefaultRequestHeaders.Add("SAP-Connectivity-Host", "svt232ccp0101.socar.local:44443");

                // IAS kullanıcısı token’ı (Principal Propagation)
                //var base64Jwt = Convert.ToBase64String(Encoding.UTF8.GetBytes(iasUserToken));
                //apiHttp.DefaultRequestHeaders.Add("SAP-Connectivity-Authentication", "Bearer " + base64Jwt);
                apiHttp.DefaultRequestHeaders.Add("SAP-Connectivity-Authentication", $"Bearer {iasUserToken}");

                //if (!string.IsNullOrEmpty(authHeader))
                //{
                //    // Eğer destination basic auth veya başka auth dönerse ekle
                //    apiHttp.DefaultRequestHeaders.Add("Authorization", authHeader);
                //}

                apiHttp.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                // 8️⃣ Asıl OData çağrısı
                var apiResp2 = await apiHttp.GetAsync($"{targetUrl}{url}");
                apiResp2.EnsureSuccessStatusCode();
                string apiResult = await apiResp2.Content.ReadAsStringAsync();

                return apiResult;
            }
            return null;
        }


        public async Task<string> CallOnPremWithIASAsync( string relativeUrl, string iasUserToken)
        {
            var vcapServices = Environment.GetEnvironmentVariable("VCAP_SERVICES");
        
            if (string.IsNullOrEmpty(vcapServices))
            {
                vcapServices = @"
 {
  ""connectivity"": [
    {
      ""binding_guid"": ""7161209a-c4bb-4813-b4f6-297e289e6d34"",
      ""binding_name"": null,
      ""credentials"": {
        ""clientid"": ""sb-clone0556ac4a46ed44d9af2b4863c54c0f6d!b590428|connectivity!b114511"",
        ""clientsecret"": ""7161209a-c4bb-4813-b4f6-297e289e6d34$sOkojUpQ9geJbPjwGiLnwWuujyNm0jV30DHfJTqVuaY="",
        ""credential-type"": ""binding-secret"",
        ""identityzone"": ""socar-cp-dev-dbs45lef"",
        ""onpremise_proxy_host"": ""connectivityproxy.internal.cf.eu10-004.hana.ondemand.com"",
        ""onpremise_proxy_http_port"": ""20003"",
        ""onpremise_proxy_ldap_port"": ""20001"",
        ""onpremise_proxy_port"": ""20003"",
        ""onpremise_proxy_rfc_port"": ""20001"",
        ""onpremise_socks5_proxy_port"": ""20004"",
        ""region_configuration_id"": ""cf-eu10-004"",
        ""tenantid"": ""90fc6982-6771-4098-9b25-4f6dfbeab91b"",
        ""tenantmode"": ""dedicated"",
        ""token-type"": [
          ""xsuaa""
        ],
        ""token_service_domain"": ""authentication.eu10.hana.ondemand.com"",
        ""token_service_url"": ""https://socar-cp-dev-dbs45lef.authentication.eu10.hana.ondemand.com"",
        ""uaadomain"": ""authentication.eu10.hana.ondemand.com"",
        ""url"": ""https://socar-cp-dev-dbs45lef.authentication.eu10.hana.ondemand.com"",
        ""verificationkey"": ""-----BEGIN PUBLIC KEY-----\nMIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEAtyJ6ZgQ5cR+q/op/WZV7\neJNjUaqMZqHjiMQkkSIJPaWlFDEiQJeDRaqZBkv9As2ocuEk9GW8xC4998lD7az2\ncCva7HzLB1FJHtnGnh1LVYmr+JlAr6C28Rt9T0nobYBT3Z21lakIsOT8/je1BOtp\n1n+ttC+bZfw5gTH5eM0cHBv5JqeznFL5ghIOTgGMLyjGO1zbTmPvwUc0nGq1vPwl\nhKB4s/NGGu6lkaM7wuRA+Ue1soNXirtE4/tlxgt+Mw+W1kCToCiw+KPf5/0adsXR\nDd9Ol/nQ6PigdNwPRHC7JinlHrZ/YGNcrD0MuURu+YSblU4YRZaA+tItZ1s7zRza\nGwIDAQAB\n-----END PUBLIC KEY-----"",
        ""xsappname"": ""clone0556ac4a46ed44d9af2b4863c54c0f6d!b590428|connectivity!b114511""
      },
      ""instance_guid"": ""0556ac4a-46ed-44d9-af2b-4863c54c0f6d"",
      ""instance_name"": ""my-connectivity"",
      ""label"": ""connectivity"",
      ""name"": ""my-connectivity"",
      ""plan"": ""lite"",
      ""provider"": null,
      ""syslog_drain_url"": null,
      ""tags"": [
        ""connectivity"",
        ""conn"",
        ""connsvc""
      ],
      ""volume_mounts"": []
    }
  ],
  ""destination"": [
    {
      ""binding_guid"": ""46a9e9d6-f4c1-4437-bf30-92fcde4de08d"",
      ""binding_name"": null,
      ""credentials"": {
        ""clientid"": ""sb-clone47170c58917a431aaeadf92972ba6a53!b590428|destination-xsappname!b404"",
        ""clientsecret"": ""46a9e9d6-f4c1-4437-bf30-92fcde4de08d$DqmA4MhKyyJ6nwk-9PlO5a0N7eBXlj7P0IP6mR4vhEU="",
        ""credential-type"": ""binding-secret"",
        ""identityzone"": ""socar-cp-dev-dbs45lef"",
        ""instanceid"": ""47170c58-917a-431a-aead-f92972ba6a53"",
        ""tenantid"": ""90fc6982-6771-4098-9b25-4f6dfbeab91b"",
        ""tenantmode"": ""dedicated"",
        ""token-type"": [
          ""xsuaa""
        ],
        ""uaadomain"": ""authentication.eu10.hana.ondemand.com"",
        ""uri"": ""https://destination-configuration.cfapps.eu10.hana.ondemand.com"",
        ""url"": ""https://socar-cp-dev-dbs45lef.authentication.eu10.hana.ondemand.com"",
        ""verificationkey"": ""-----BEGIN PUBLIC KEY-----\nMIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEAtyJ6ZgQ5cR+q/op/WZV7\neJNjUaqMZqHjiMQkkSIJPaWlFDEiQJeDRaqZBkv9As2ocuEk9GW8xC4998lD7az2\ncCva7HzLB1FJHtnGnh1LVYmr+JlAr6C28Rt9T0nobYBT3Z21lakIsOT8/je1BOtp\n1n+ttC+bZfw5gTH5eM0cHBv5JqeznFL5ghIOTgGMLyjGO1zbTmPvwUc0nGq1vPwl\nhKB4s/NGGu6lkaM7wuRA+Ue1soNXirtE4/tlxgt+Mw+W1kCToCiw+KPf5/0adsXR\nDd9Ol/nQ6PigdNwPRHC7JinlHrZ/YGNcrD0MuURu+YSblU4YRZaA+tItZ1s7zRza\nGwIDAQAB\n-----END PUBLIC KEY-----"",
        ""xsappname"": ""clone47170c58917a431aaeadf92972ba6a53!b590428|destination-xsappname!b404""
      },
      ""instance_guid"": ""47170c58-917a-431a-aead-f92972ba6a53"",
      ""instance_name"": ""my-destination"",
      ""label"": ""destination"",
      ""name"": ""my-destination"",
      ""plan"": ""lite"",
      ""provider"": null,
      ""syslog_drain_url"": null,
      ""tags"": [
        ""destination"",
        ""conn"",
        ""connsvc""
      ],
      ""volume_mounts"": []
    }
  ],
  ""xsuaa"": [
    {
      ""binding_guid"": ""4f03ebd4-83ba-422e-af7e-b304b67c2c2c"",
      ""binding_name"": null,
      ""credentials"": {
        ""apiurl"": ""https://api.authentication.eu10.hana.ondemand.com"",
        ""clientid"": ""sb-btc-socar-front!t590428"",
        ""clientsecret"": ""4f03ebd4-83ba-422e-af7e-b304b67c2c2c$yyooGRQ9ME_trMqvQpy-I1xgtbt8EiReLo4g6MfiJZk="",
        ""credential-type"": ""binding-secret"",
        ""identityzone"": ""socar-cp-dev-dbs45lef"",
        ""identityzoneid"": ""90fc6982-6771-4098-9b25-4f6dfbeab91b"",
        ""sburl"": ""https://internal-xsuaa.authentication.eu10.hana.ondemand.com"",
        ""serviceInstanceId"": ""eb9172c4-49c3-41e2-96b8-8f90ed29d9c9"",
        ""subaccountid"": ""90fc6982-6771-4098-9b25-4f6dfbeab91b"",
        ""tenantid"": ""90fc6982-6771-4098-9b25-4f6dfbeab91b"",
        ""tenantmode"": ""dedicated"",
        ""uaadomain"": ""authentication.eu10.hana.ondemand.com"",
        ""url"": ""https://socar-cp-dev-dbs45lef.authentication.eu10.hana.ondemand.com"",
        ""verificationkey"": ""-----BEGIN PUBLIC KEY-----\nMIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEAtyJ6ZgQ5cR+q/op/WZV7\neJNjUaqMZqHjiMQkkSIJPaWlFDEiQJeDRaqZBkv9As2ocuEk9GW8xC4998lD7az2\ncCva7HzLB1FJHtnGnh1LVYmr+JlAr6C28Rt9T0nobYBT3Z21lakIsOT8/je1BOtp\n1n+ttC+bZfw5gTH5eM0cHBv5JqeznFL5ghIOTgGMLyjGO1zbTmPvwUc0nGq1vPwl\nhKB4s/NGGu6lkaM7wuRA+Ue1soNXirtE4/tlxgt+Mw+W1kCToCiw+KPf5/0adsXR\nDd9Ol/nQ6PigdNwPRHC7JinlHrZ/YGNcrD0MuURu+YSblU4YRZaA+tItZ1s7zRza\nGwIDAQAB\n-----END PUBLIC KEY-----"",
        ""xsappname"": ""btc-socar-front!t590428"",
        ""zoneid"": ""90fc6982-6771-4098-9b25-4f6dfbeab91b""
      },
      ""instance_guid"": ""eb9172c4-49c3-41e2-96b8-8f90ed29d9c9"",
      ""instance_name"": ""btc-socar-front"",
      ""label"": ""xsuaa"",
      ""name"": ""btc-socar-front"",
      ""plan"": ""application"",
      ""provider"": null,
      ""syslog_drain_url"": null,
      ""tags"": [
        ""xsuaa""
      ],
      ""volume_mounts"": []
    },
    
  ]
}
";
            }

                dynamic services = JObject.Parse(vcapServices);
            // 1️⃣ Destination service bilgilerini al
            var destinationService = services["destination"][0];
            string destClientId = destinationService["credentials"]["clientid"].ToString();
            string destClientSecret = destinationService["credentials"]["clientsecret"].ToString();
            string destTokenUrl = destinationService["credentials"]["url"].ToString() + "/oauth/token";
            string destServiceUrl = destinationService["credentials"]["uri"].ToString();

            // 2️⃣ Destination access token al
            using var http = new HttpClient();
            var destBody = new FormUrlEncodedContent(new[]
            {
        new KeyValuePair<string,string>("grant_type", "client_credentials"),
        new KeyValuePair<string,string>("client_id", destClientId),
        new KeyValuePair<string,string>("client_secret", destClientSecret),
    });

            var destTokenResp = await http.PostAsync(destTokenUrl, destBody);
            var destTokenJson = JObject.Parse(await destTokenResp.Content.ReadAsStringAsync());
            string destAccessToken = destTokenJson["access_token"]!.ToString();

            // 3️⃣ Destination config oku
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", destAccessToken);
            var destResp = await http.GetAsync($"{destServiceUrl}/destination-configuration/v1/destinations/CPQ_PP_DENEME");
            var destJson = JObject.Parse(await destResp.Content.ReadAsStringAsync());

            string targetUrl = destJson["destinationConfiguration"]["URL"]!.ToString();
            string backendHost = new Uri(targetUrl).Host + (new Uri(targetUrl).IsDefaultPort ? "" : $":{new Uri(targetUrl).Port}");

            // 4️⃣ Connectivity service bilgilerini al
            var connectivityService = services["connectivity"][0];
            string connClientId = connectivityService["credentials"]["clientid"].ToString();
            string connClientSecret = connectivityService["credentials"]["clientsecret"].ToString();
            string connTokenUrl = connectivityService["credentials"]["url"].ToString() + "/oauth/token";
            string connProxyHost = connectivityService["credentials"]["onpremise_proxy_host"].ToString();
            string connProxyPort = connectivityService["credentials"]["onpremise_proxy_http_port"].ToString();

            // 5️⃣ Connectivity token al
            var connBody = new FormUrlEncodedContent(new[]
            {
        new KeyValuePair<string,string>("grant_type", "client_credentials"),
        new KeyValuePair<string,string>("client_id", connClientId),
        new KeyValuePair<string,string>("client_secret", connClientSecret),
    });

            var connTokenResp = await http.PostAsync(connTokenUrl, connBody);
            var connTokenJson = JObject.Parse(await connTokenResp.Content.ReadAsStringAsync());
            string connAccessToken = connTokenJson["access_token"]!.ToString();

            // 6️⃣ OnPrem API çağrısı -> connectivity proxy üzerinden
            var handler = new HttpClientHandler
            {
                Proxy = new WebProxy($"http://{connProxyHost}:{connProxyPort}", false),
                UseProxy = true
            };

            using var apiHttp = new HttpClient(handler, true);

            // Proxy ve SCC header’ları
            apiHttp.DefaultRequestHeaders.Add("Proxy-Authorization", $"Bearer {connAccessToken}");
            apiHttp.DefaultRequestHeaders.Add("SAP-Connectivity-SCC-Location_ID", "CP_DEV");

            // Backend host
            apiHttp.DefaultRequestHeaders.Add("SAP-Connectivity-Host", backendHost);

            // IAS kullanıcısı token’ı (Principal Propagation)
            apiHttp.DefaultRequestHeaders.Add("SAP-Connectivity-UserToken", iasUserToken);

            apiHttp.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            // 7️⃣ Çağrı
            var apiResp = await apiHttp.GetAsync($"{targetUrl}{relativeUrl}");
            apiResp.EnsureSuccessStatusCode();

            return await apiResp.Content.ReadAsStringAsync();
        }


    }

}
