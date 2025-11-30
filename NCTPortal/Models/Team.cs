namespace NCTPortal.Models
{
    public class Team
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Track { get; set; }
        public string? College { get; set; }
        public string? LeaderUserId { get; set; }
        public ApplicationUser? Leader { get; set; }
        public List<TeamMember> Members { get; set; } = new();
        public List<Submission> Submissions { get; set; } = new();
    }

    public class TeamMember
    {
        public int Id { get; set; }
        public int TeamId { get; set; }
        public Team? Team { get; set; }
        public string UserId { get; set; } = string.Empty;
        public ApplicationUser? User { get; set; }
        public bool IsCaptain { get; set; }
    }
}
