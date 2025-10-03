using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SapMiddleware.DTO;
using SapMiddleware.Helper;
using SapMiddleware.Services;
using SapMiddleware.Utils;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace SapMiddleware.Controllers
{
    //[Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class ContactController : ControllerBase
    {
        private readonly ContactService _contactService;

        private readonly DestinationHelper _destClient;

        public ContactController(ContactService contactService, DestinationHelper destClient)
        {
            _contactService = contactService;
            _destClient = destClient;
        }

        [HttpGet]
        public async Task<IActionResult> GetContactDetail()
        {
            ContactDto contact = new ContactDto();
            try
            {
                contact = await _contactService.GetContactAsync();
            }
            catch(Exception ex)
            {
                Console.WriteLine(ex.Message);
            }
            
            return Ok(contact);
        }

        [HttpGet("test")]
        public async Task<ActionResult> Test()
        {
            try
            {

                var response = await _destClient.CallSapViaApprouterAsync("/sap/opu/odata/sap/ZCP_CONTACT_DETAILS_SRV/ContactsSet?$format=json");
        
                return Ok(new Res() {response= response, code="200" });
            }
            catch (System.Exception ex)
            {
                return Ok(new Res() { code = "99", message = ex.Message });
            }
        }


        [HttpGet("test2")]
        public async Task<ActionResult> Test2()
        {
            try
            {

                var response = await _destClient.CallSapViaApprouterAsync("/sap/opu/odata/sap/ZCP_CONTACT_DETAILS_SRV/ContactsSet(Index=0,Bukrs='')?sap-client=100&$expand=ContactsToContacts");

                return Ok(new Res() { response = response, code = "200" });
            }
            catch (System.Exception ex)
            {
                return Ok(new Res() { code = "99", message = ex.Message });
            }
        }

        [HttpGet("test3")]
        public async Task<ActionResult> Test3()
        {
            try
            {

                var response = await _destClient.CallSapViaApprouterAsync("/sap/opu/odata/sap/ZCP_NOTIFICATION_SRV/NotificationHeaderSet?sap-client=100&$skip=0&$top=100");

                return Ok(new Res() { response = response, code = "200" });
            }
            catch (System.Exception ex)
            {
                return Ok(new Res() { code = "99", message = ex.Message });
            }
        }



        [HttpGet("test4")]
        public async Task<ActionResult> Test4()
        {
            try
            {

                var response = await _destClient.GetHttpClientAsyncNew("/sap/opu/odata/sap/ZCP_NOTIFICATION_SRV/NotificationHeaderSet?sap-client=100&$skip=0&$top=100");

                return Ok(new Res() { response = response, code = "200" });
            }
            catch (System.Exception ex)
            {
                return Ok(new Res() { code = "99", message = ex.Message });
            }
        }

        [HttpGet("test5")]
        public async Task<ActionResult> Test5()
        {
            try
            {

                var response = await _destClient.GetHttpClientAsyncNew("/sap/opu/odata/sap/ZCP_CONTACT_DETAILS_SRV/ContactsSet(Index=0,Bukrs='')?sap-client=100&$expand=ContactsToContacts");

                return Ok(new Res() { response = response, code = "200" });
            }
            catch (System.Exception ex)
            {
                return Ok(new Res() { code = "99", message = ex.Message });
            }
        }


        [HttpGet("iasTokenTest")]
        public async Task<ActionResult> iasTokenTest(string token)
        {
            try
            {
                //var claims = User.Claims.ToList();

                // Örnek: Ad, Soyad, Email
                //var givenName = User.FindFirst("given_name")?.Value;
                //var familyName = User.FindFirst("family_name")?.Value;
                //var email = User.FindFirst("email")?.Value;
                //var allClaims = User.Claims.Select(c => new { c.Type, c.Value }).ToList();
                var response = await _destClient.CallSapOdataWithIASAsync("/sap/opu/odata/sap/ZCP_CONTACT_DETAILS_SRV/ContactsSet(Index=0,Bukrs='')?sap-client=100&$expand=ContactsToContacts", token);

                return Ok(new Res() { response = response, code = "200" });
            }
            catch (System.Exception ex)
            {
                return Ok(new Res() { code = "99", message = ex.Message });
            }
        }
    }
}
