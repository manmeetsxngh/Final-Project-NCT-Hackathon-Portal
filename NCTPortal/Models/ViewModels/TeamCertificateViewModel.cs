using System;

namespace NCTPortal.ViewModels
{
    public class TeamCertificateViewModel
    {
        // e.g. "2025"
        public string EventYear { get; set; } = "";

        // e.g. "NCT Hackathon"
        public string EventName { get; set; } = "";

        // e.g. "Team Phoenix"
        public string TeamName { get; set; } = "";

        // e.g. "for participating in the NCT Hackathon competition."
        public string AwardText { get; set; } = "";

        // "Alice • Bob • Charlie"
        public string MemberNamesLine { get; set; } = "";
    }
}
