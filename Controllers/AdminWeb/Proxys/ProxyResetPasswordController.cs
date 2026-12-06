using AppVidaSana.Controllers.AdminWeb.Proxys.HttpResponseHelper;
using AppVidaSana.Models.Dtos.AdminWeb_Dtos;
using AppVidaSana.Models.Dtos.Reset_Password_Dtos;
using AppVidaSana.ProducesResponseType.AdminWeb;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace AppVidaSana.Controllers.AdminWeb.Proxys
{
    [EnableCors("RulesCORS")]
    [ApiController]
    [Tags("Proxy - Reset Password")]
    [ApiExplorerSettings(GroupName = "proxy")]
    [Route("proxy/reset-password")]
    public class ProxyResetPasswordController : ControllerBase
    {
        private readonly IHttpClientFactory _clientFactory;
        private const string apiUrl = "SERVER";
        private const string apiKeyHeaderName = "ApiKeyHeaderName";
        private const string apiKey = "API_KEY";

        public ProxyResetPasswordController(IHttpClientFactory clientFactory)
        {
            _clientFactory = clientFactory;
        }

        [HttpPut]
        public async Task<IActionResult> ProxyResetPaswordAsync([FromBody] ResetPasswordDto values)
        {
            var client = _clientFactory.CreateClient();
            var api = Environment.GetEnvironmentVariable(apiUrl);
            client.DefaultRequestHeaders.Add(Environment.GetEnvironmentVariable(apiKeyHeaderName)!, Environment.GetEnvironmentVariable(apiKey));

            var url = $"https://{api}/api/forgot-password/reset-password";

            return await this.PostPutDeleteHandleRegularRequestAsync(client, "PUT", url, values);
        }
    }
}
