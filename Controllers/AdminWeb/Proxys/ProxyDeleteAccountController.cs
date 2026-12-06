using AppVidaSana.Controllers.AdminWeb.Proxys.HttpResponseHelper;
using AppVidaSana.Models.Dtos.Account_Profile_Dtos;
using AppVidaSana.ProducesResponseType.Authenticator;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Headers;
using System.Text.Json;

namespace AppVidaSana.Controllers.AdminWeb.Proxys
{
    [EnableCors("RulesCORS")]
    [ApiController]
    [Tags("Proxy - Delete Account")]
    [ApiExplorerSettings(GroupName = "proxy")]
    [Route("proxy/account")]
    public class ProxyDeleteAccountController : ControllerBase
    {
        private readonly IHttpClientFactory _clientFactory;
        private const string apiUrl = "SERVER";
        private const string apiKeyHeaderName = "ApiKeyHeaderName";
        private const string apiKey = "API_KEY";

        public ProxyDeleteAccountController(IHttpClientFactory clientFactory)
        {
            _clientFactory = clientFactory;
        }

        [HttpPost("delete")]
        public async Task<IActionResult> ProxyDeleteAccountAsync([FromBody] LoginDto values)
        {
            var client = _clientFactory.CreateClient();
            var api = Environment.GetEnvironmentVariable(apiUrl);
            client.DefaultRequestHeaders.Add(Environment.GetEnvironmentVariable(apiKeyHeaderName)!, Environment.GetEnvironmentVariable(apiKey));

            var loginUrl = $"https://{api}/api/auth/login";
            var loginResponse = await client.PostAsJsonAsync(loginUrl, values);
            var loginBody = await loginResponse.Content.ReadAsStringAsync();

            if (!loginResponse.IsSuccessStatusCode)
            {
                return this.HandleErrorResponse(loginResponse, loginBody);
            }

            LoginResponse? authResponse;
            try
            {
                authResponse = JsonSerializer.Deserialize<LoginResponse>(loginBody, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });
            }
            catch (JsonException)
            {
                return StatusCode(StatusCodes.Status502BadGateway,
                    new { message = "El servicio de autenticación devolvió una respuesta inválida." });
            }

            var auth = authResponse?.auth;
            if (auth is null || auth.accountID == Guid.Empty || string.IsNullOrWhiteSpace(auth.accessToken))
            {
                return StatusCode(StatusCodes.Status502BadGateway,
                    new { message = "El servicio de autenticación devolvió una respuesta incompleta." });
            }

            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", auth.accessToken);

            var deleteUrl = $"https://{api}/api/accounts/{auth.accountID}";

            return await this.PostPutDeleteHandleRegularRequestAsync(client, "DELETE", deleteUrl, null);
        }
    }
}
