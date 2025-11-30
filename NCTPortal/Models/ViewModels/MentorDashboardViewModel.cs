namespace NCTPortal.ViewModels
{
    public class MentorDashboardViewModel
    {
        public List<MentorFeedbackItem> Feedbacks { get; set; } = new();
    }

    public class MentorFeedbackItem
    {
        public string TeamName { get; set; } = "";
        public string Title { get; set; } = "";
        public string Comment { get; set; } = "";
        public DateTime CreatedAt { get; set; }
    }
}
