namespace NCTPortal.Models
{
    public enum SubmissionType { Blueprint = 0, Final = 1 }

    public class Submission
    {
        public int Id { get; set; }
        public int TeamId { get; set; }
        public Team? Team { get; set; }
        public SubmissionType Type { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? RepoUrl { get; set; }
        public string? FilePath { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
