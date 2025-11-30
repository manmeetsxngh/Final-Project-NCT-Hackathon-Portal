namespace NCTPortal.Models.Options
{
    public class EmailSettings
    {
        public bool Enabled { get; set; } = false;         // flip to true when configured
        public string Host { get; set; } = "";              // e.g., "smtp.gmail.com"
        public int Port { get; set; } = 587;
        public bool UseStartTls { get; set; } = true;       // STARTTLS
        public string Username { get; set; } = "";          // SMTP user
        public string Password { get; set; } = "";          // SMTP pass/app password
        public string FromAddress { get; set; } = "";       // "noreply@yourdomain.com"
        public string FromName { get; set; } = "NCT Portal";
        // Optional coordinator inbox for system alerts
        public string? CoordinatorInbox { get; set; } = null;
    }
}
