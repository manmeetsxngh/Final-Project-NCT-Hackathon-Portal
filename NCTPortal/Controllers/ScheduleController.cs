using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NCTPortal.Data;

namespace NCTPortal.Controllers
{
    // No controller-level role restriction
    [Authorize] // require login in general
    public class ScheduleController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly IEmailSender _email;

        public ScheduleController(ApplicationDbContext db, IEmailSender email)
        {
            _db = db;
            _email = email;
        }

        // 👇 View-only for authenticated users (students, judges, mentors, coordinators)
        [Authorize(Roles = "Student,Coordinator,Judge,Mentor")]
        public async Task<IActionResult> Index(int? teamId, string? room, DateTime? day)
        {
            var q = _db.ScheduleSlots
                .Include(s => s.Team)
                .AsQueryable();

            if (teamId.HasValue) q = q.Where(s => s.TeamId == teamId);
            if (!string.IsNullOrWhiteSpace(room)) q = q.Where(s => s.Room == room);
            if (day.HasValue)
            {
                var d0 = day.Value.Date;
                var d1 = d0.AddDays(1);
                q = q.Where(s => s.StartUtc >= d0 && s.StartUtc < d1);
            }

            var items = await q.OrderBy(s => s.StartUtc).ToListAsync();

            ViewBag.Teams = await _db.Teams.OrderBy(t => t.Name)
                                  .Select(t => new { t.Id, t.Name }).ToListAsync();
            ViewBag.Rooms = await _db.ScheduleSlots.Select(s => s.Room!)
                                  .Where(r => r != null).Distinct().OrderBy(r => r).ToListAsync();

            return View(items);
        }

        // 👇 Coordinator-only actions
        [Authorize(Roles = "Coordinator")]
        public async Task<IActionResult> Create()
        {
            ViewBag.Teams = await _db.Teams.OrderBy(t => t.Name).ToListAsync();
            return View();
        }

        [Authorize(Roles = "Coordinator")]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(int? teamId, DateTime startLocal, int minutes, string? room)
        {
            var slot = new Models.ScheduleSlot
            {
                TeamId = teamId,
                StartUtc = DateTime.SpecifyKind(startLocal, DateTimeKind.Local).ToUniversalTime(),
                EndUtc = DateTime.SpecifyKind(startLocal, DateTimeKind.Local).AddMinutes(minutes).ToUniversalTime(),
                Room = room,
                Status = "scheduled"
            };

            _db.ScheduleSlots.Add(slot);
            await _db.SaveChangesAsync();

            if (slot.TeamId.HasValue)
            {
                var team = await _db.Teams
                    .Include(t => t.Members).ThenInclude(m => m.User)
                    .FirstOrDefaultAsync(t => t.Id == slot.TeamId.Value);

                if (team != null)
                {
                    var recipients = team.Members
                        .Select(m => m.User!.Email!)
                        .Where(e => !string.IsNullOrWhiteSpace(e))
                        .Distinct()
                        .ToList();

                    if (recipients.Count > 0)
                    {
                        var whenL = slot.StartUtc.ToLocalTime().ToString("f");
                        var html = $@"<p>Your team <strong>{team.Name}</strong> has a scheduled slot.</p>
                                      <p><strong>When:</strong> {whenL}<br/>
                                         <strong>Room:</strong> {slot.Room}</p>";
                        foreach (var r in recipients)
                            await _email.SendEmailAsync(r, $"Schedule assigned – {team.Name}", html);
                    }
                }
            }

            TempData["Msg"] = "Slot created.";
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Coordinator")]
        public async Task<IActionResult> Edit(int id)
        {
            var s = await _db.ScheduleSlots.FindAsync(id);
            if (s == null) return NotFound();

            ViewBag.Teams = await _db.Teams.OrderBy(t => t.Name).ToListAsync();
            ViewBag.StartLocal = s.StartUtc.ToLocalTime().ToString("yyyy-MM-ddTHH:mm");
            var minutes = (int)(s.EndUtc - s.StartUtc).TotalMinutes;
            ViewBag.Minutes = minutes <= 0 ? 15 : minutes;
            return View(s);
        }

        [Authorize(Roles = "Coordinator")]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, int? teamId, DateTime startLocal, int minutes, string? room, string status)
        {
            var s = await _db.ScheduleSlots.FindAsync(id);
            if (s == null) return NotFound();

            s.TeamId = teamId;
            s.StartUtc = DateTime.SpecifyKind(startLocal, DateTimeKind.Local).ToUniversalTime();
            s.EndUtc = DateTime.SpecifyKind(startLocal, DateTimeKind.Local).AddMinutes(minutes).ToUniversalTime();
            s.Room = room;
            s.Status = status;

            await _db.SaveChangesAsync();

            if (s.TeamId.HasValue)
            {
                var team = await _db.Teams
                    .Include(t => t.Members).ThenInclude(m => m.User)
                    .FirstOrDefaultAsync(t => t.Id == s.TeamId.Value);

                if (team != null)
                {
                    var recipients = team.Members
                        .Select(m => m.User!.Email!)
                        .Where(e => !string.IsNullOrWhiteSpace(e))
                        .Distinct()
                        .ToList();

                    if (recipients.Count > 0)
                    {
                        var whenL = s.StartUtc.ToLocalTime().ToString("f");
                        var html = $@"<p>Your team <strong>{team.Name}</strong> has an updated schedule slot.</p>
                                      <p><strong>When:</strong> {whenL}<br/>
                                         <strong>Room:</strong> {s.Room}<br/>
                                         <strong>Status:</strong> {s.Status}</p>";
                        foreach (var r in recipients)
                            await _email.SendEmailAsync(r, $"Schedule updated – {team.Name}", html);
                    }
                }
            }

            TempData["Msg"] = "Slot updated.";
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Coordinator")]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var s = await _db.ScheduleSlots.FindAsync(id);
            if (s != null)
            {
                _db.ScheduleSlots.Remove(s);
                await _db.SaveChangesAsync();
                TempData["Msg"] = "Slot deleted.";
            }
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Coordinator")]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkNoShow(int id)
        {
            var s = await _db.ScheduleSlots.FindAsync(id);
            if (s == null) return NotFound();
            s.Status = "no_show";
            await _db.SaveChangesAsync();
            TempData["Msg"] = "Marked as no-show.";
            return RedirectToAction(nameof(Index));
        }
    }
}
