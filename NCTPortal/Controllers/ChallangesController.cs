using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NCTPortal.Data;
using NCTPortal.Models;

namespace NCTPortal.Controllers
{
    [Authorize]
    public class ChallengesController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _um;

        public ChallengesController(ApplicationDbContext db, UserManager<ApplicationUser> um)
        {
            _db = db; _um = um;
        }

        // ---------- Student ----------

        [Authorize(Roles = "Student")]
        public async Task<IActionResult> Index()
        {
            // Seed demo challenges if DB empty (dev convenience)
            await EnsureSampleChallengesAsync();

            var me = await _um.GetUserAsync(User);
            var active = await _db.Challenges
                .Where(c => c.IsActive)
                .OrderBy(c => c.DueUtc ?? DateTime.MaxValue)
                .ThenBy(c => c.Title)
                .ToListAsync();

            var my = await _db.StudentChallenges
                .Where(s => s.UserId == me!.Id)
                .ToListAsync();

            ViewBag.My = my.ToDictionary(x => x.ChallengeId, x => x.Status);
            return View(active);
        }

        [Authorize(Roles = "Student")]
        public async Task<IActionResult> Details(int id)
        {
            var me = await _um.GetUserAsync(User);
            var c = await _db.Challenges.FindAsync(id);
            if (c == null || !c.IsActive) return NotFound();

            var sc = await _db.StudentChallenges
                .FirstOrDefaultAsync(x => x.ChallengeId == id && x.UserId == me!.Id);

            ViewBag.Progress = sc;
            return View(c);
        }

        [Authorize(Roles = "Student")]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Start(int id)
        {
            var me = await _um.GetUserAsync(User);
            var exists = await _db.StudentChallenges.AnyAsync(x => x.ChallengeId == id && x.UserId == me!.Id);
            if (!exists)
            {
                _db.StudentChallenges.Add(new StudentChallenge
                {
                    ChallengeId = id,
                    UserId = me!.Id,
                    Status = "in_progress"
                });
                await _db.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Details), new { id });
        }

        [Authorize(Roles = "Student")]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Submit(int id, string? submittedUrl, string? notes)
        {
            var me = await _um.GetUserAsync(User);
            var sc = await _db.StudentChallenges
                .FirstOrDefaultAsync(x => x.ChallengeId == id && x.UserId == me!.Id);

            if (sc == null)
            {
                sc = new StudentChallenge { ChallengeId = id, UserId = me!.Id };
                _db.StudentChallenges.Add(sc);
            }

            sc.SubmittedUrl = submittedUrl;
            sc.Notes = notes;
            sc.Status = "submitted";
            sc.SubmittedUtc = DateTime.UtcNow;

            await _db.SaveChangesAsync();
            TempData["Msg"] = "Submitted!";
            return RedirectToAction(nameof(Details), new { id });
        }

        [Authorize(Roles = "Student")]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Complete(int id)
        {
            var me = await _um.GetUserAsync(User);
            var sc = await _db.StudentChallenges
                .FirstOrDefaultAsync(x => x.ChallengeId == id && x.UserId == me!.Id);

            if (sc != null)
            {
                sc.Status = "completed";
                sc.CompletedUtc = DateTime.UtcNow;
                await _db.SaveChangesAsync();
                TempData["Msg"] = "Marked as completed.";
            }
            return RedirectToAction(nameof(Details), new { id });
        }

        // ---------- Coordinator ----------
        [Authorize(Roles = "Coordinator")]
        public async Task<IActionResult> Manage()
        {
            var items = await _db.Challenges
                .OrderByDescending(c => c.IsActive)
                .ThenBy(c => c.DueUtc ?? DateTime.MaxValue)
                .ThenBy(c => c.Title)
                .ToListAsync();
            return View(items);
        }

        [Authorize(Roles = "Coordinator")]
        public IActionResult Create() => View(new Challenge());

        [Authorize(Roles = "Coordinator")]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Challenge c)
        {
            if (string.IsNullOrWhiteSpace(c.Title))
                ModelState.AddModelError(nameof(c.Title), "Title required.");
            if (!ModelState.IsValid) return View(c);

            c.CreatedUtc = DateTime.UtcNow;
            _db.Challenges.Add(c);
            await _db.SaveChangesAsync();
            TempData["Msg"] = "Challenge created.";
            return RedirectToAction(nameof(Manage));
        }

        [Authorize(Roles = "Coordinator")]
        public async Task<IActionResult> Edit(int id)
        {
            var c = await _db.Challenges.FindAsync(id);
            return c == null ? NotFound() : View(c);
        }

        [Authorize(Roles = "Coordinator")]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Challenge input)
        {
            var c = await _db.Challenges.FindAsync(id);
            if (c == null) return NotFound();

            if (string.IsNullOrWhiteSpace(input.Title))
                ModelState.AddModelError(nameof(input.Title), "Title required.");
            if (!ModelState.IsValid) return View(input);

            c.Title = input.Title;
            c.Description = input.Description;
            c.Points = input.Points;
            c.DueUtc = input.DueUtc;
            c.IsActive = input.IsActive;

            await _db.SaveChangesAsync();
            TempData["Msg"] = "Saved.";
            return RedirectToAction(nameof(Manage));
        }

        [Authorize(Roles = "Coordinator")]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var c = await _db.Challenges.FindAsync(id);
            if (c != null) { _db.Challenges.Remove(c); await _db.SaveChangesAsync(); }
            TempData["Msg"] = "Deleted.";
            return RedirectToAction(nameof(Manage));
        }

        // ---------- Seed a few demo challenges (dev convenience) ----------
        private async Task EnsureSampleChallengesAsync()
        {
            if (await _db.Challenges.AnyAsync()) return;

            var now = DateTime.UtcNow;
            _db.Challenges.AddRange(
                new Challenge
                {
                    Title = "Build the Team Landing Page",
                    Description = "<p>Create a responsive landing page (Razor Pages) with a hero, features, and CTA. Include a dark mode.</p>",
                    Points = 50,
                    DueUtc = now.AddDays(10),
                    IsActive = true,
                    CreatedUtc = now
                },
                new Challenge
                {
                    Title = "Database ER Diagram (Text Spec)",
                    Description = "<p>Write a clear ER description for Teams, Members, Submissions, Challenges, Scores (no image, text only).</p>",
                    Points = 30,
                    DueUtc = now.AddDays(7),
                    IsActive = true,
                    CreatedUtc = now
                },
                new Challenge
                {
                    Title = "Submit Demo Video",
                    Description = "<p>Record a 60–90s Loom showing your dashboard, team join/leave flow, and challenges list.</p>",
                    Points = 40,
                    DueUtc = now.AddDays(14),
                    IsActive = true,
                    CreatedUtc = now
                }
            );

            await _db.SaveChangesAsync();
        }
    }
}
