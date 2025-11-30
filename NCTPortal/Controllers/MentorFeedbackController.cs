using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NCTPortal.Data;
using NCTPortal.Models;
using NCTPortal.ViewModels;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace NCTPortal.Controllers
{
    [Authorize(Roles = "Mentor")]
    public class MentorFeedbackController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _um;

        public MentorFeedbackController(ApplicationDbContext db, UserManager<ApplicationUser> um)
        {
            _db = db;
            _um = um;
        }

        // --------------------------------------------------------------------
        // Index: teams this mentor is assigned to + count / last update
        // --------------------------------------------------------------------
        public async Task<IActionResult> Index()
        {
            var me = await _um.GetUserAsync(User);
            if (me == null) return Unauthorized();

            // IDs of teams this mentor is assigned to
            var teamIds = await _db.MentorAssignments
                .Where(a => a.MentorUserId == me.Id)
                .Select(a => a.TeamId)
                .Distinct()
                .ToListAsync();

            // Build rows for the view
            var teams = await _db.Teams
                .Where(t => teamIds.Contains(t.Id))
                .OrderBy(t => t.Name)
                .Select(t => new TeamFeedbackRowViewModel
                {
                    TeamId = t.Id,
                    TeamName = t.Name,
                    FeedbackCount = _db.MentorFeedbacks
                        .Count(f => f.TeamId == t.Id && f.MentorUserId == me.Id),
                    LastUpdated = _db.MentorFeedbacks
                        .Where(f => f.TeamId == t.Id && f.MentorUserId == me.Id)
                        .OrderByDescending(f => f.UpdatedAt ?? f.CreatedAt)
                        .Select(f => (DateTime?)(f.UpdatedAt ?? f.CreatedAt))
                        .FirstOrDefault()
                })
                .ToListAsync();

            return View(teams);
        }

        // --------------------------------------------------------------------
        // CREATE: new feedback for a team this mentor is assigned to
        // --------------------------------------------------------------------
        [HttpGet]
        public async Task<IActionResult> Create(int teamId)
        {
            var me = await _um.GetUserAsync(User);
            if (me == null) return Unauthorized();

            var assigned = await _db.MentorAssignments
                .AnyAsync(a => a.TeamId == teamId && a.MentorUserId == me.Id);

            if (!assigned) return Forbid();

            ViewBag.TeamName = await _db.Teams
                .Where(t => t.Id == teamId)
                .Select(t => t.Name)
                .FirstOrDefaultAsync() ?? $"Team #{teamId}";

            return View(new MentorFeedback { TeamId = teamId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(MentorFeedback input)
        {
            var me = await _um.GetUserAsync(User);
            if (me == null) return Unauthorized();

            var assigned = await _db.MentorAssignments
                .AnyAsync(a => a.TeamId == input.TeamId && a.MentorUserId == me.Id);

            if (!assigned) return Forbid();

            if (string.IsNullOrWhiteSpace(input.Comment))
                ModelState.AddModelError(nameof(input.Comment), "Comment cannot be empty.");

            if (!ModelState.IsValid)
            {
                ViewBag.TeamName = await _db.Teams
                    .Where(t => t.Id == input.TeamId)
                    .Select(t => t.Name)
                    .FirstOrDefaultAsync() ?? $"Team #{input.TeamId}";
                return View(input);
            }

            input.MentorUserId = me.Id;
            input.Comment = input.Comment.Trim();
            input.CreatedAt = DateTime.UtcNow;
            input.UpdatedAt = null;

            _db.MentorFeedbacks.Add(input);
            await _db.SaveChangesAsync();

            TempData["Msg"] = "Feedback submitted.";
            // redirect back to mentor dashboard after save
            return RedirectToAction("Mentor", "Dashboard");
        }

        // --------------------------------------------------------------------
        // EDIT: mentor can edit only their own feedback
        // --------------------------------------------------------------------
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var me = await _um.GetUserAsync(User);
            if (me == null) return Unauthorized();

            var fb = await _db.MentorFeedbacks
                .FirstOrDefaultAsync(x => x.Id == id && x.MentorUserId == me.Id);

            if (fb == null) return NotFound();

            ViewBag.TeamName = await _db.Teams
                .Where(t => t.Id == fb.TeamId)
                .Select(t => t.Name)
                .FirstOrDefaultAsync() ?? $"Team #{fb.TeamId}";

            return View(fb);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, MentorFeedback input)
        {
            var me = await _um.GetUserAsync(User);
            if (me == null) return Unauthorized();

            var fb = await _db.MentorFeedbacks
                .FirstOrDefaultAsync(x => x.Id == id && x.MentorUserId == me.Id);

            if (fb == null) return NotFound();

            if (string.IsNullOrWhiteSpace(input.Comment))
                ModelState.AddModelError(nameof(input.Comment), "Comment cannot be empty.");

            if (!ModelState.IsValid)
            {
                ViewBag.TeamName = await _db.Teams
                    .Where(t => t.Id == fb.TeamId)
                    .Select(t => t.Name)
                    .FirstOrDefaultAsync() ?? $"Team #{fb.TeamId}";
                return View(input);
            }

            fb.Title = input.Title;
            fb.Comment = input.Comment.Trim();
            fb.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();

            TempData["Msg"] = "Feedback updated.";
            return RedirectToAction("Mentor", "Dashboard");
        }

        // --------------------------------------------------------------------
        // DELETE: mentor can delete only their own feedback
        // --------------------------------------------------------------------
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var me = await _um.GetUserAsync(User);
            if (me == null) return Unauthorized();

            var fb = await _db.MentorFeedbacks
                .FirstOrDefaultAsync(x => x.Id == id && x.MentorUserId == me.Id);

            if (fb != null)
            {
                _db.MentorFeedbacks.Remove(fb);
                await _db.SaveChangesAsync();
                TempData["Msg"] = "Feedback deleted.";
            }

            return RedirectToAction("Mentor", "Dashboard");
        }
    }
}
