using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using NCTPortal.Models;

namespace NCTPortal.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

        public DbSet<Team> Teams => Set<Team>();
        public DbSet<TeamMember> TeamMembers => Set<TeamMember>();
        public DbSet<Submission> Submissions => Set<Submission>();
        public DbSet<Rubric> Rubrics => Set<Rubric>();
        public DbSet<RubricCriterion> RubricCriteria => Set<RubricCriterion>();
        public DbSet<JudgeScore> JudgeScores => Set<JudgeScore>();
        public DbSet<MentorAssignment> MentorAssignments => Set<MentorAssignment>();
        public DbSet<ScheduleSlot> ScheduleSlots => Set<ScheduleSlot>();
        public DbSet<Announcement> Announcements => Set<Announcement>();
        public DbSet<SurveyResponse> SurveyResponses => Set<SurveyResponse>();
        public DbSet<CertificateIssue> CertificateIssues => Set<CertificateIssue>();

        // NEW
        public DbSet<Challenge> Challenges => Set<Challenge>();
        public DbSet<StudentChallenge> StudentChallenges => Set<StudentChallenge>();
        // NEW (Step 7A)
        public DbSet<JudgeFeedback> JudgeFeedbacks => Set<JudgeFeedback>();

        public DbSet<MentorFeedback> MentorFeedbacks => Set<MentorFeedback>();


        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<Team>()
                .HasOne(t => t.Leader)
                .WithMany()
                .HasForeignKey(t => t.LeaderUserId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<TeamMember>()
                .HasOne(tm => tm.Team)
                .WithMany(t => t.Members)
                .HasForeignKey(tm => tm.TeamId);

            builder.Entity<TeamMember>()
                .HasOne(tm => tm.User)
                .WithMany()
                .HasForeignKey(tm => tm.UserId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<Submission>()
                .HasOne(s => s.Team)
                .WithMany(t => t.Submissions)
                .HasForeignKey(s => s.TeamId);

            builder.Entity<JudgeScore>()
                .HasOne(js => js.Team)
                .WithMany()
                .HasForeignKey(js => js.TeamId);

            builder.Entity<JudgeScore>()
                .HasOne(js => js.Criterion)
                .WithMany()
                .HasForeignKey(js => js.RubricCriterionId);

            builder.Entity<MentorAssignment>()
                .HasOne(ma => ma.Team)
                .WithMany()
                .HasForeignKey(ma => ma.TeamId);

            builder.Entity<ScheduleSlot>()
                .HasOne(ss => ss.Team)
                .WithMany()
                .HasForeignKey(ss => ss.TeamId)
                .OnDelete(DeleteBehavior.NoAction);

            // Challenges
            builder.Entity<StudentChallenge>()
                .HasIndex(x => new { x.ChallengeId, x.UserId })
                .IsUnique();

            builder.Entity<StudentChallenge>()
                .HasOne(sc => sc.Challenge)
                .WithMany()
                .HasForeignKey(sc => sc.ChallengeId)
                .OnDelete(DeleteBehavior.Cascade);

            // --- NEW: JudgeFeedback ---
            builder.Entity<JudgeFeedback>()
                .HasIndex(x => new { x.TeamId, x.JudgeUserId, x.Round })
                .IsUnique(); // 1 feedback per judge per team per round (editable)

            builder.Entity<MentorFeedback>()
                .HasIndex(x => new { x.TeamId, x.MentorUserId });


            // If you want cascade delete when team is removed (rare):
            // builder.Entity<JudgeFeedback>()
            //     .HasOne<Team>() // no nav prop on model
            //     .WithMany()
            //     .HasForeignKey(x => x.TeamId)
            //     .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
