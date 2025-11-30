namespace NCTPortal.Models
{
    public class JudgeScore
    {
        public int Id { get; set; }
        public int TeamId { get; set; }
        public Team? Team { get; set; }

        public int RubricCriterionId { get; set; }
        public RubricCriterion? Criterion { get; set; }

        public string JudgeUserId { get; set; } = string.Empty;
        public ApplicationUser? Judge { get; set; }

        public int Score { get; set; } // 0..MaxScore
        public string? Comment { get; set; }
        public string? Round { get; set; } // prelim/final
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
