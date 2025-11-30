namespace NCTPortal.Models.ViewModels
{
    public class RubricEditVm
    {
        public int Id { get; set; }            // 0 for new
        public string Name { get; set; } = "";
        public bool IsActive { get; set; }

        public List<CriterionVm> Criteria { get; set; } = new();

        public class CriterionVm
        {
            public int Id { get; set; }            // 0 for new
            public string Name { get; set; } = "";
            public int MaxScore { get; set; } = 10;
            public double Weight { get; set; } = 1.0;
        }
    }
}
