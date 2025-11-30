namespace NCTPortal.Models
{
    public class ScheduleSlot
    {
        public int Id { get; set; }
        public int? TeamId { get; set; }
        public Team? Team { get; set; }
        public DateTime StartUtc { get; set; }
        public DateTime EndUtc { get; set; }
        public string? Room { get; set; }
        public string Status { get; set; } = "scheduled"; // scheduled|done|no_show
    }

    public class Announcement
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;
        public string Audience { get; set; } = "all"; // all|students|mentors|judges|coordinators
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    public class SurveyResponse
    {
        public int Id { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public string JsonPayload { get; set; } = "{}";
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    public class CertificateIssue
    {
        public int Id { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string Type { get; set; } = "Participation"; // Participation|Appreciation
        public string Serial { get; set; } = Guid.NewGuid().ToString("N");
        public DateTime IssuedAt { get; set; } = DateTime.UtcNow;
    }
}
