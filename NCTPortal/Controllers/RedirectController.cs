using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using NCTPortal.Models;

namespace NCTPortal.Controllers
{
    [Authorize]
    public class RedirectController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        public RedirectController(UserManager<ApplicationUser> userManager)
        {
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return RedirectToPage("/Account/Login", new { area = "Identity" });

            var roles = await _userManager.GetRolesAsync(user);

            if (roles.Contains("Coordinator")) return RedirectToAction("Coordinator", "Dashboard");
            if (roles.Contains("Judge")) return RedirectToAction("Judge", "Dashboard");
            if (roles.Contains("Mentor")) return RedirectToAction("Mentor", "Dashboard");
            if (roles.Contains("Student")) return RedirectToAction("Student", "Dashboard");

            // Fallback: log out if no role
            return RedirectToPage("/Account/Logout", new { area = "Identity", returnUrl = "/" });
        }
    }
}
