using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NCTPortal.Models
{
    public class StudentChallenge
    {
        public int Id { get; set; }

        [Required]
        public int ChallengeId { get; set; }

        [Required]
        public string UserId { get; set; } = "";

        [ForeignKey(nameof(ChallengeId))]
        public Challenge? Challenge { get; set; }

        // "not_started" | "in_progress" | "submitted" | "completed" | "abandoned"
        [Required, MaxLength(20)]
        public string Status { get; set; } = "in_progress";

        [MaxLength(300)]
        public string? SubmittedUrl { get; set; }

        public string? Notes { get; set; }

        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
        public DateTime? SubmittedUtc { get; set; }
        public DateTime? CompletedUtc { get; set; }
    }
}
