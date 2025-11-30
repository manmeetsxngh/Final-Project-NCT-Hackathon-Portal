using System;

namespace NCTPortal.ViewModels
{
    public class TeamFeedbackRowViewModel
    {
        public int TeamId { get; set; }
        public string TeamName { get; set; } = string.Empty;
        public int FeedbackCount { get; set; }
        public DateTime? LastUpdated { get; set; }
    }
}
