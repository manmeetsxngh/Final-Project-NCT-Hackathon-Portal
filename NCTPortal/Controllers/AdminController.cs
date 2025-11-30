using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;

namespace NCTPortal.Controllers
{
    [Authorize(Roles = "Coordinator")]
    public class AdminController : Controller
    {
        private readonly IEmailSender _email;
        public AdminController(IEmailSender email) { _email = email; }

        // GET: /Admin/EmailTest
        public IActionResult EmailTest() => View();

        // POST: /Admin/EmailTest
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> EmailTest(string to, string subject, string message)
        {
            if (string.IsNullOrWhiteSpace(to))
            {
                TempData["Msg"] = "Please enter a recipient email address.";
                return View();
            }

            if (string.IsNullOrWhiteSpace(subject)) subject = "NCT Portal Test Email";
            if (string.IsNullOrWhiteSpace(message)) message = "<p>This is a test email from NCT Portal.</p>";

            await _email.SendEmailAsync(to, subject, message);
            TempData["Msg"] = $"Email sent to {to}.";
            return View();
        }
    }
}
