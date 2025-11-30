using System;
using System.Collections.Generic;

namespace NCTPortal.ViewModels
{
    public class CoordinatorDashboardViewModel
    {
        // KPIs
        public int TeamCount { get; set; }
        public int StudentCount { get; set; }
        public int JudgeCount { get; set; }
        public int MentorCount { get; set; }
        public int SubmissionCount { get; set; }
        public int PendingReviews { get; set; }
        public int UpcomingSlots { get; set; }
        public int AnnouncementCount { get; set; }
        public int PendingCertificates { get; set; }

        // Tables
        public List<UpcomingSlotRow> NextSchedule { get; set; } = new();
        public List<RecentSubmissionRow> RecentSubmissions { get; set; } = new();

        // Helper rows
        public class UpcomingSlotRow
        {
            public int Id { get; set; }
            public string? TeamName { get; set; }
            public DateTime StartUtc { get; set; }
            public int Minutes { get; set; }
            public string Status { get; set; } = "scheduled";
        }

        public class RecentSubmissionRow
        {
            public int Id { get; set; }
            public string? TeamName { get; set; }
            public DateTime CreatedUtc { get; set; }
            public string? Title { get; set; }
            public bool AnyScore { get; set; }
        }
    }
}
