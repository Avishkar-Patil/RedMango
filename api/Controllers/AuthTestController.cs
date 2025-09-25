using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using RedMangoApi.Utility;

namespace RedMangoApi.Controllers
{
    [Route("api/AuthTest")]
    [ApiController]
    public class AuthTestController : ControllerBase
    {
        [HttpGet]
        [Authorize]
        public async Task<ActionResult<string>> GetSomething()
        {
            return "You are authenticated";
        }

        [HttpGet("{id:int}")]
        [Authorize(Roles =SD.Admin_Role)]
        public async Task<ActionResult<string>> GetSomething(int id)
        {
            return "You are Authorized with role of admin";
        }
    }
}
