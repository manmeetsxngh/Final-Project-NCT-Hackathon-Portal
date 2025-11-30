using System.Collections.Generic;
using NCTPortal.Models;

namespace NCTPortal.ViewModels
{
    public class StudentDashboardViewModel
    {
        public ApplicationUser Me { get; set; } = default!;
        public Team? Team { get; set; }
        public List<Submission> Submissions { get; set; } = new();
        public List<ScheduleSlot> UpcomingSlots { get; set; } = new();
    }
}
