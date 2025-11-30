using System;

namespace NCTPortal.Models
{
    public class MentorFeedback
    {
        public int Id { get; set; }

        // Which team this feedback is for
        public int TeamId { get; set; }
        public Team? Team { get; set; }

        // Which mentor wrote it
        public string MentorUserId { get; set; } = string.Empty;
        public ApplicationUser? MentorUser { get; set; }

        // Content
        public string Title { get; set; } = string.Empty;
        public string Comment { get; set; } = string.Empty;

        // Optional tags (you can ignore this in the UI if you don’t use it)
        public string? Tags { get; set; }

        // Audit info
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }
    }
}
