using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NCTPortal.Data;
using NCTPortal.Models;

namespace NCTPortal.Controllers
{
    [Authorize]
    public class AnnouncementsController : Controller
    {
        private readonly ApplicationDbContext _db;
        public AnnouncementsController(ApplicationDbContext db) { _db = db; }

        // Everyone can read the list
        [HttpGet]
        public async Task<IActionResult> Index(string? audience = null)
        {
            var q = _db.Announcements.AsNoTracking().OrderByDescending(a => a.CreatedAt);
            if (!string.IsNullOrWhiteSpace(audience))
            {
                q = q.Where(a => a.Audience == audience)
                     .OrderByDescending(a => a.CreatedAt);
            }
            var items = await q.ToListAsync();
            ViewBag.Audience = audience;
            return View(items);
        }

        // Details (read-only)
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var a = await _db.Announcements.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
            if (a == null) return NotFound();
            return View(a);
        }

        // ---------- Coordinator-only CRUD ----------

        [Authorize(Roles = "Coordinator")]
        [HttpGet]
        public IActionResult Create()
        {
            return View(new Announcement { Audience = "all" });
        }

        [Authorize(Roles = "Coordinator")]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Announcement input)
        {
            if (string.IsNullOrWhiteSpace(input.Title))
                ModelState.AddModelError(nameof(input.Title), "Title is required.");
            if (string.IsNullOrWhiteSpace(input.Audience))
                input.Audience = "all";

            if (!ModelState.IsValid) return View(input);

            input.CreatedAt = DateTime.UtcNow;
            _db.Announcements.Add(input);
            await _db.SaveChangesAsync();

            TempData["Msg"] = "Announcement published.";
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Coordinator")]
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var a = await _db.Announcements.FindAsync(id);
            if (a == null) return NotFound();
            return View(a);
        }

        [Authorize(Roles = "Coordinator")]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Announcement input)
        {
            var a = await _db.Announcements.FindAsync(id);
            if (a == null) return NotFound();

            if (string.IsNullOrWhiteSpace(input.Title))
                ModelState.AddModelError(nameof(input.Title), "Title is required.");

            if (!ModelState.IsValid) return View(input);

            a.Title = input.Title;
            a.Body = input.Body;
            a.Audience = string.IsNullOrWhiteSpace(input.Audience) ? "all" : input.Audience;

            await _db.SaveChangesAsync();
            TempData["Msg"] = "Announcement updated.";
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Coordinator")]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var a = await _db.Announcements.FindAsync(id);
            if (a != null)
            {
                _db.Announcements.Remove(a);
                await _db.SaveChangesAsync();
                TempData["Msg"] = "Announcement deleted.";
            }
            return RedirectToAction(nameof(Index));
        }

        // Partial for dashboards (latest N)
        [HttpGet]
        public async Task<IActionResult> Latest(int count = 5, string? audience = null)
        {
            var q = _db.Announcements.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(audience))
                q = q.Where(a => a.Audience == audience || a.Audience == "all");

            var items = await q.OrderByDescending(a => a.CreatedAt)
                               .Take(Math.Clamp(count, 1, 20))
                               .ToListAsync();
            return PartialView("_LatestAnnouncements", items);
        }
    }
}
