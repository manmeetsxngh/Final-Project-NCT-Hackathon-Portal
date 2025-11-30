using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.Extensions.Options;
using MimeKit;
using NCTPortal.Models.Options;

namespace NCTPortal.Services.Email
{
    // We implement the Identity UI IEmailSender so you can reuse it anywhere (including Identity flows if needed)
    public class EmailSender : IEmailSender
    {
        private readonly EmailSettings _cfg;

        public EmailSender(IOptions<EmailSettings> options)
        {
            _cfg = options.Value;
        }

        public async Task SendEmailAsync(string email, string subject, string htmlMessage)
        {
            if (!_cfg.Enabled) return; // soft-disable in dev

            var msg = new MimeMessage();
            msg.From.Add(new MailboxAddress(_cfg.FromName, _cfg.FromAddress));
            msg.To.Add(MailboxAddress.Parse(email));
            msg.Subject = subject;

            var body = new BodyBuilder { HtmlBody = htmlMessage };
            msg.Body = body.ToMessageBody();

            using var client = new SmtpClient();
            await client.ConnectAsync(_cfg.Host, _cfg.Port,
                _cfg.UseStartTls ? SecureSocketOptions.StartTls : SecureSocketOptions.Auto);

            if (!string.IsNullOrEmpty(_cfg.Username))
                await client.AuthenticateAsync(_cfg.Username, _cfg.Password);

            await client.SendAsync(msg);
            await client.DisconnectAsync(true);
        }

        // helper for multiple recipients
        public async Task SendBulkAsync(IEnumerable<string> recipients, string subject, string htmlMessage)
        {
            foreach (var r in recipients.Distinct().Where(s => !string.IsNullOrWhiteSpace(s)))
                await SendEmailAsync(r, subject, htmlMessage);
        }
    }
}
