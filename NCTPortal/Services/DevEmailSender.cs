using Microsoft.AspNetCore.Identity.UI.Services;
using System.Threading.Tasks;

namespace NCTPortal.Services.Email
{
    // Fake email sender for development — no real SMTP
    public class DevEmailSender : IEmailSender
    {
        public Task SendEmailAsync(string email, string subject, string htmlMessage)
        {
            // Logs to console/output window for testing instead of sending email
            System.Console.WriteLine("===================================");
            System.Console.WriteLine("📧 DevEmailSender - Simulated Email");
            System.Console.WriteLine($"To: {email}");
            System.Console.WriteLine($"Subject: {subject}");
            System.Console.WriteLine("Body:");
            System.Console.WriteLine(htmlMessage);
            System.Console.WriteLine("===================================");

            return Task.CompletedTask;
        }
    }
}
