using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace NCTPortal.Controllers
{
    // Public landing; no login required
    [AllowAnonymous]
    public class HomeController : Controller
    {
        public IActionResult Index() => View();

        // Optional: simple privacy/about pages
        public IActionResult About() => View();
        public IActionResult Privacy() => View();
    }
}
