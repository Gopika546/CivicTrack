
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CivicTrack.Controllers.API
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class RoleTestController : ControllerBase
    {
        // GET: api/roletest/citizen
        [HttpGet("citizen")]
        [Authorize(Roles = "Citizen")]
        public IActionResult CitizenOnly()
        {
            return Ok(new
            {
                message = "Citizen access granted."
            });
        }

        // GET: api/roletest/worker
        [HttpGet("worker")]
        [Authorize(Roles = "Worker")]
        public IActionResult WorkerOnly()
        {
            return Ok(new
            {
                message = "Worker access granted."
            });
        }

        // GET: api/roletest/admin
        [HttpGet("admin")]
        [Authorize(Roles = "Admin")]
        public IActionResult AdminOnly()
        {
            return Ok(new
            {
                message = "Admin access granted."
            });
        }
    }
}
