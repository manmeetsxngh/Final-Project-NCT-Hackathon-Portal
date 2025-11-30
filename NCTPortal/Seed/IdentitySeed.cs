// Seed/IdentitySeed.cs
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NCTPortal.Data;
using NCTPortal.Models;

namespace NCTPortal
{
    public static class IdentitySeed
    {
        public static async Task RunAsync(IServiceProvider sp)
        {
            using var scope = sp.CreateScope();
            var ctx = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            await ctx.Database.MigrateAsync();

            var userMgr = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var roleMgr = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

            string[] roles = { "Student", "Mentor", "Judge", "Coordinator" };
            foreach (var r in roles)
                if (!await roleMgr.RoleExistsAsync(r))
                    await roleMgr.CreateAsync(new IdentityRole(r));

            async Task<ApplicationUser> EnsureUser(string email, string role, string display)
            {
                var u = await userMgr.FindByEmailAsync(email);
                if (u == null)
                {
                    u = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true, DisplayName = display };
                    await userMgr.CreateAsync(u, "Pass@123");
                }
                if (!await userMgr.IsInRoleAsync(u, role))
                    await userMgr.AddToRoleAsync(u, role);
                return u;
            }

            var coord = await EnsureUser("coord@nct.test", "Coordinator", "Coordinator");
            var judge = await EnsureUser("judge@nct.test", "Judge", "Judge Jane");
            var mentor = await EnsureUser("mentor@nct.test", "Mentor", "Mentor Max");
            var stud1 = await EnsureUser("stud1@nct.test", "Student", "Alice");
            var stud2 = await EnsureUser("stud2@nct.test", "Student", "Bob");

            if (!await ctx.Teams.AnyAsync())
            {
                var team = new Models.Team { Name = "Team Phoenix", Track = "AI", College = "NCT", LeaderUserId = stud1.Id };
                ctx.Teams.Add(team);
                await ctx.SaveChangesAsync();

                ctx.TeamMembers.AddRange(
                    new Models.TeamMember { TeamId = team.Id, UserId = stud1.Id, IsCaptain = true },
                    new Models.TeamMember { TeamId = team.Id, UserId = stud2.Id, IsCaptain = false }
                );

                var rubric = new Models.Rubric { Name = "Main Rubric", IsActive = true };
                ctx.Rubrics.Add(rubric);
                await ctx.SaveChangesAsync();

                ctx.RubricCriteria.AddRange(
                    new Models.RubricCriterion { RubricId = rubric.Id, Name = "Innovation", MaxScore = 10, Weight = 1.5 },
                    new Models.RubricCriterion { RubricId = rubric.Id, Name = "Impact", MaxScore = 10, Weight = 1.2 },
                    new Models.RubricCriterion { RubricId = rubric.Id, Name = "Technical Execution", MaxScore = 10, Weight = 1.3 }
                );

                ctx.ScheduleSlots.Add(new Models.ScheduleSlot
                {
                    TeamId = team.Id,
                    StartUtc = DateTime.UtcNow.AddDays(1),
                    EndUtc = DateTime.UtcNow.AddDays(1).AddMinutes(15),
                    Room = "A1",
                    Status = "scheduled"
                });

                ctx.Announcements.Add(new Models.Announcement
                {
                    Title = "Welcome!",
                    Body = "Check your schedule and submit your blueprint by tonight.",
                    Audience = "all"
                });

                await ctx.SaveChangesAsync();

                ctx.MentorAssignments.Add(new Models.MentorAssignment { TeamId = team.Id, MentorUserId = mentor.Id, Notes = "Meet them at 3PM" });
                await ctx.SaveChangesAsync();
            }
        }
    }
}
