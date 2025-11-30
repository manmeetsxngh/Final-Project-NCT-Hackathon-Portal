namespace NCTPortal.Models
{
    public class Rubric
    {
        public int Id { get; set; }
        public string Name { get; set; } = "Default Rubric";
        public List<RubricCriterion> Criteria { get; set; } = new();
        public bool IsActive { get; set; } = true;
    }

    public class RubricCriterion
    {
        public int Id { get; set; }
        public int RubricId { get; set; }
        public Rubric? Rubric { get; set; }
        public string Name { get; set; } = string.Empty;
        public int MaxScore { get; set; } = 10;
        public double Weight { get; set; } = 1.0; // weighting multiplier
    }
}
