namespace NCTPortal.Models.Options
{
    public class EventSettings
    {
        // ISO 8601 in UTC, e.g., "2025-11-30T18:30:00Z"
        public DateTime? SubmissionDeadlineUtc { get; set; }

        public bool ResultsPublished { get; set; } = false;

    }
}
