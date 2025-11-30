namespace NCTPortal.Models
{
    public class MentorAssignment
    {
        public int Id { get; set; }
        public int TeamId { get; set; }
        public Team? Team { get; set; }

        public string MentorUserId { get; set; } = string.Empty;
        public ApplicationUser? Mentor { get; set; }

        public string? Notes { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
