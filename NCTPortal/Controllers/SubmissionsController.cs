using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.Identity.UI.Services;
using NCTPortal.Data;
using NCTPortal.Models;
using NCTPortal.Models.Options;

namespace NCTPortal.Controllers
{
    [Authorize]
    public class SubmissionsController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _userMgr;
        private readonly IWebHostEnvironment _env;
        private readonly IOptions<EventSettings> _eventOptions;
        private readonly IEmailSender _email;

        public SubmissionsController(
            ApplicationDbContext db,
            UserManager<ApplicationUser> userMgr,
            IWebHostEnvironment env,
            IOptions<EventSettings> eventOptions,
            IEmailSender email)
        {
            _db = db;
            _userMgr = userMgr;
            _env = env;
            _eventOptions = eventOptions;
            _email = email;
        }

        // =========================================================
        // NEW: /Submissions (All) — staff view
        // Students who hit this are redirected to their own page.
        // =========================================================
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            // If student, show their page instead
            if (User.IsInRole("Student"))
                return RedirectToAction(nameof(Mine));

            // Allow coordinators, judges, mentors (and any other staff) to view all
            if (!(User.IsInRole("Coordinator") || User.IsInRole("Judge") || User.IsInRole("Mentor")))
                return Forbid();

            // Schema-safe projection:
            // - Don’t assume CreatedUtc exists (we’ll sort by Id desc)
            // - Compute "Scored" by checking JudgeScores for the team
            var rows = await _db.Submissions
                .Include(s => s.Team)
                .OrderByDescending(s => s.Id)
                .Select(s => new SubmissionRowVM
                {
                    Id = s.Id,
                    TeamName = s.Team != null ? s.Team.Name : "(Unknown)",
                    Title = s.Title ?? "",
                    Type = s.Type.ToString(),
                    FilePath = s.FilePath,
                    RepoUrl = s.RepoUrl,
                    Scored = _db.JudgeScores.Any(js => js.TeamId == s.TeamId)
                })
                .ToListAsync();

            return View(rows);
        }

        // A tiny row VM for the Index list
        public class SubmissionRowVM
        {
            public int Id { get; set; }
            public string TeamName { get; set; } = "";
            public string Title { get; set; } = "";
            public string Type { get; set; } = "";
            public string? FilePath { get; set; }
            public string? RepoUrl { get; set; }
            public bool Scored { get; set; }
        }

        // =========================================================
        // Existing: Student “Mine” page (unchanged)
        // =========================================================
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> Mine()
        {
            var me = await _userMgr.GetUserAsync(User);
            if (me == null) return Unauthorized();

            var myTeam = await _db.Teams
                .Include(t => t.Submissions)
                .Include(t => t.Members).ThenInclude(m => m.User)
                .Where(t => t.Members.Any(m => m.UserId == me.Id))
                .FirstOrDefaultAsync();

            if (myTeam == null)
            {
                TempData["Msg"] = "Create or join a team first.";
                return RedirectToAction("Student", "Dashboard");
            }

            return View(myTeam);
        }

        // =========================================================
        // Existing: Student GET Upload (unchanged)
        // =========================================================
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> Upload()
        {
            var me = await _userMgr.GetUserAsync(User);
            if (me == null) return Unauthorized();

            var hasTeam = await _db.TeamMembers.AnyAsync(x => x.UserId == me.Id);
            if (!hasTeam)
            {
                TempData["Msg"] = "Create or join a team first.";
                return RedirectToAction("Student", "Dashboard");
            }

            var deadline = _eventOptions.Value.SubmissionDeadlineUtc;
            if (deadline.HasValue && DateTime.UtcNow > deadline.Value)
            {
                TempData["Msg"] = "Submission deadline has passed.";
                return RedirectToAction(nameof(Mine));
            }

            return View();
        }

        // =========================================================
        // Existing: Student POST Upload (unchanged)
        // =========================================================
        [HttpPost, ValidateAntiForgeryToken]
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> Upload(SubmissionType type, string title, string? repoUrl, IFormFile? file)
        {
            var me = await _userMgr.GetUserAsync(User);
            if (me == null) return Unauthorized();

            var deadline = _eventOptions.Value.SubmissionDeadlineUtc;
            if (deadline.HasValue && DateTime.UtcNow > deadline.Value)
            {
                TempData["Msg"] = "Submission deadline has passed.";
                return RedirectToAction(nameof(Mine));
            }

            var team = await _db.Teams
                .Include(t => t.Members).ThenInclude(m => m.User)
                .Where(t => t.Members.Any(m => m.UserId == me.Id))
                .FirstOrDefaultAsync();

            if (team == null)
            {
                TempData["Msg"] = "Create or join a team first.";
                return RedirectToAction("Student", "Dashboard");
            }

            string? savedPath = null;
            if (file != null && file.Length > 0)
            {
                var folder = Path.Combine(_env.WebRootPath, "uploads", team.Id.ToString());
                Directory.CreateDirectory(folder);

                var stamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss");
                var name = $"{stamp}_{Path.GetFileName(file.FileName)}";
                var full = Path.Combine(folder, name);

                using (var fs = System.IO.File.Create(full))
                {
                    await file.CopyToAsync(fs);
                }

                savedPath = $"/uploads/{team.Id}/{name}";
            }

            var s = new Submission
            {
                TeamId = team.Id,
                Type = type,
                Title = title,
                RepoUrl = repoUrl,
                FilePath = savedPath,
                CreatedAt = DateTime.UtcNow
            };

            _db.Submissions.Add(s);
            await _db.SaveChangesAsync();

            // Email team members
            var recipients = team.Members
                .Select(m => m.User!.Email)
                .Where(e => !string.IsNullOrWhiteSpace(e))
                .Distinct()
                .ToList();

            var link = Url.Action("Mine", "Submissions", null, Request.Scheme);
            var html = $@"
                <p><strong>{team.Name}</strong> submitted: <em>{title}</em> ({type}).</p>
                {(string.IsNullOrEmpty(savedPath) ? "" : $"<p>File: <a href=\"{savedPath}\">download</a></p>")}
                {(string.IsNullOrEmpty(repoUrl) ? "" : $"<p>Repository: <a href=\"{repoUrl}\">{repoUrl}</a></p>")}
                <p>View your submissions: <a href=""{link}"">{link}</a></p>";

            foreach (var r in recipients)
                await _email.SendEmailAsync(r!, $"Submission received – {team.Name}", html);

            TempData["Msg"] = "Submission saved.";
            return RedirectToAction(nameof(Mine));
        }

        // =========================================================
        // Optional: serve uploaded files through MVC (role-gated if needed)
        // =========================================================
        [HttpGet]
        public IActionResult Download(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !path.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase))
                return BadRequest();

            var physical = Path.Combine(_env.WebRootPath, path.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));

            if (!System.IO.File.Exists(physical))
                return NotFound();

            var contentType = "application/octet-stream";
            var fileName = Path.GetFileName(physical);
            var bytes = System.IO.File.ReadAllBytes(physical);
            return File(bytes, contentType, fileName);
        }
    }
}
