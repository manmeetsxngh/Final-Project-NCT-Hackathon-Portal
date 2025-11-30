using System.ComponentModel.DataAnnotations;

namespace NCTPortal.Models
{
    public class JudgeFeedback
    {
        public int Id { get; set; }

        [Required]
        public int TeamId { get; set; }

        // Optional if you use multi-round events (e.g., "prelim", "final")
        [MaxLength(24)]
        public string? Round { get; set; }

        [Required]
        public string JudgeUserId { get; set; } = "";

        [MaxLength(120)]
        public string? Title { get; set; }

        [Required]
        public string Comment { get; set; } = "";

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }

        // (optional) future fields:
        // public bool VisibleToTeam { get; set; } = true;
        // public int? ScoreSnapshot { get; set; } // cached overall
    }
}
