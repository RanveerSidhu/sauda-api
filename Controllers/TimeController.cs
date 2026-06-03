using GALerp_API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GALerp_API.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class TimeController : ControllerBase
    {
        [HttpGet("currentTime")]
        public IActionResult GetCurrentTime()
        {
            DateTimeOffset currentTime = DateTimeOffset.Now;

            var result = new
            {
                DateTime = currentTime.ToString("yyyy-MM-ddTHH:mm:sszzz"),
                TimeZone = TimeZoneInfo.Local.StandardName
            };

            return Ok(ApiResponse.Ok(result));;
        }
    }
}
