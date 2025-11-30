using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NCTPortal.Data;
using NCTPortal.Models;

namespace NCTPortal.Controllers
{
    [Authorize(Roles = "Student,Mentor,Judge,Coordinator")]
    public class FeedbackController : Controller
    {
        private readonly ApplicationDbContext _db;
        public FeedbackController(ApplicationDbContext db) { _db = db; }

        // Read-only view of all feedback for a team.
        // If teamId is null:
        //   - Student -> their team
        //   - Mentor  -> first assigned team (or 404 if none)
        [HttpGet]
        public async Task<IActionResult> Team(int? teamId)
        {
            // Resolve teamId sensibly per role
            if (!teamId.HasValue)
            {
                if (User.IsInRole("Student"))
                {
                    var meId = User.GetUserId(); // small helper below
                    teamId = await _db.TeamMembers
                        .Where(m => m.UserId == meId)
                        .Select(m => (int?)m.TeamId)
                        .FirstOrDefaultAsync();
                }
                else if (User.IsInRole("Mentor"))
                {
                    var meId = User.GetUserId();
                    teamId = await _db.MentorAssignments
                        .Where(a => a.MentorUserId == meId)
                        .Select(a => (int?)a.TeamId)
                        .FirstOrDefaultAsync();
                }
            }

            if (!teamId.HasValue) return NotFound();

            // Authorization for mentors: must be assigned to this team
            if (User.IsInRole("Mentor"))
            {
                var meId = User.GetUserId();
                var assigned = await _db.MentorAssignments
                    .AnyAsync(a => a.TeamId == teamId.Value && a.MentorUserId == meId);
                if (!assigned) return Forbid();
            }

            // Students: must be member of that team
            if (User.IsInRole("Student"))
            {
                var meId = User.GetUserId();
                var isMember = await _db.TeamMembers
                    .AnyAsync(m => m.TeamId == teamId.Value && m.UserId == meId);
                if (!isMember) return Forbid();
            }

            // Pull data
            var team = await _db.Teams
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == teamId.Value);
            if (team == null) return NotFound();

            var judgeFeedback = await _db.JudgeFeedbacks   // your existing table
                .AsNoTracking()
                .Where(f => f.TeamId == team.Id)
                .OrderByDescending(f => f.CreatedAt)
                .ToListAsync();

            var mentorFeedback = await _db.MentorFeedbacks // your existing table
                .AsNoTracking()
                .Where(f => f.TeamId == team.Id)
                .OrderByDescending(f => f.CreatedAt)
                .ToListAsync();

            var vm = new TeamFeedbackVm
            {
                TeamId = team.Id,
                TeamName = team.Name,
                JudgeFeedback = judgeFeedback,
                MentorFeedback = mentorFeedback
            };

            return View(vm); // Views/Feedback/Team.cshtml
        }
    }

    // Minimal helper to read the current user's id
    static class ClaimsHelpers
    {
        public static string GetUserId(this System.Security.Claims.ClaimsPrincipal user)
            => user.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value;
    }

    public class TeamFeedbackVm
    {
        public int TeamId { get; set; }
        public string TeamName { get; set; } = "";
        public List<JudgeFeedback> JudgeFeedback { get; set; } = new();
        public List<MentorFeedback> MentorFeedback { get; set; } = new();
    }
}
