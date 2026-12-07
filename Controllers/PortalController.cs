using Microsoft.AspNetCore.Mvc;

namespace CivicTrack.Controllers
{
    public class PortalController : Controller
    {
        [HttpGet]
        public IActionResult Index() => View();
    }
}
