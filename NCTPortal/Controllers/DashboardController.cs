using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NCTPortal.Data;
using NCTPortal.Models;
using NCTPortal.ViewModels;
using System.Linq;
using System.Threading.Tasks;

namespace NCTPortal.Controllers
{
    [Authorize]
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;

        public DashboardController(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
        {
            _db = db;
            _userManager = userManager;
        }

        // -------------------- COORDINATOR --------------------
        [Authorize(Roles = "Coordinator")]
        public async Task<IActionResult> Coordinator()
        {
            var students = await _userManager.GetUsersInRoleAsync("Student");
            var judges = await _userManager.GetUsersInRoleAsync("Judge");
            var mentors = await _userManager.GetUsersInRoleAsync("Mentor");

            var teamCount = await _db.Teams.CountAsync();
            var submissionCount = await _db.Submissions.CountAsync();
            var announcementCnt = await _db.Announcements.CountAsync();

            // TODO: replace with your real pending certificate logic
            var certPending = 0;

            // Pending reviews: submissions that have NO judge scores yet
            var pendingReviews = await _db.Submissions
                .Where(s => !_db.JudgeScores.Any(js => js.TeamId == s.TeamId))
                .CountAsync();

            var now = System.DateTime.UtcNow;

            var nextSlots = await _db.ScheduleSlots
                .Include(s => s.Team)
                .Where(s => s.StartUtc >= now)
                .OrderBy(s => s.StartUtc)
                .Take(5)
                .Select(s => new CoordinatorDashboardViewModel.UpcomingSlotRow
                {
                    Id = s.Id,
                    TeamName = s.Team != null ? s.Team.Name : "(Unassigned)",
                    StartUtc = s.StartUtc,
                    Status = s.Status
                })
                .ToListAsync();

            // Sort recent submissions by Id desc as a fallback
            var recentSubs = await _db.Submissions
                .Include(s => s.Team)
                .OrderByDescending(s => s.Id)
                .Take(5)
                .Select(s => new CoordinatorDashboardViewModel.RecentSubmissionRow
                {
                    Id = s.Id,
                    TeamName = s.Team != null ? s.Team.Name : "(Unknown)",
                    Title = s.Title,
                    AnyScore = _db.JudgeScores.Any(js => js.TeamId == s.TeamId)
                })
                .ToListAsync();

            var vm = new CoordinatorDashboardViewModel
            {
                TeamCount = teamCount,
                StudentCount = students.Count,
                JudgeCount = judges.Count,
                MentorCount = mentors.Count,
                SubmissionCount = submissionCount,
                PendingReviews = pendingReviews,
                UpcomingSlots = await _db.ScheduleSlots.CountAsync(s => s.StartUtc >= now),
                AnnouncementCount = announcementCnt,
                PendingCertificates = certPending,
                NextSchedule = nextSlots,
                RecentSubmissions = recentSubs
            };

            return View(vm);
        }

        // -------------------- STUDENT --------------------
        [Authorize(Roles = "Student")]
        [HttpGet]
        public async Task<IActionResult> Student()
        {
            var me = await _userManager.GetUserAsync(User);
            if (me == null)
                return RedirectToPage("/Account/Login", new { area = "Identity" });

            // Student's team (if any)
            var team = await _db.Teams
                .Include(t => t.Members).ThenInclude(m => m.User)
                .Include(t => t.Submissions)
                .FirstOrDefaultAsync(t => t.Members.Any(m => m.UserId == me.Id));

            // Upcoming slots for that team (optional)
            var upcoming = await _db.ScheduleSlots
                .Include(s => s.Team)
                .Where(s => team != null && s.TeamId == team.Id
                            && s.StartUtc > System.DateTime.UtcNow.AddMinutes(-5))
                .OrderBy(s => s.StartUtc)
                .Take(5)
                .ToListAsync();

            var vm = new StudentDashboardViewModel
            {
                Me = me,
                Team = team,
                Submissions = team?.Submissions?.OrderByDescending(s => s.Id).Take(10).ToList()
                                ?? new System.Collections.Generic.List<Submission>(),
                UpcomingSlots = upcoming
            };

            return View(vm); // Views/Dashboard/Student.cshtml
        }

        // -------------------- JUDGE --------------------
        [Authorize(Roles = "Judge")]
        [HttpGet]
        public IActionResult Judge()
        {
            // Minimal stub - build later
            return View(); // Views/Dashboard/Judge.cshtml
        }

        // -------------------- MENTOR --------------------
        [Authorize(Roles = "Mentor")]
        [HttpGet]
        public IActionResult Mentor()
        {
            // Minimal stub - build later
            return View(); // Views/Dashboard/Mentor.cshtml
        }
    }
}
