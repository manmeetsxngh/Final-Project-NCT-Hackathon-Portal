using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NCTPortal.Data;
using NCTPortal.Models;

namespace NCTPortal.Controllers
{
    [Authorize(Roles = "Coordinator")]
    public class MentorFeedbackAdminController : Controller
    {
        private readonly ApplicationDbContext _db;
        public MentorFeedbackAdminController(ApplicationDbContext db) { _db = db; }

        // Overview: teams with counts
        public async Task<IActionResult> Index()
        {
            var data = await _db.MentorFeedbacks
                .GroupBy(f => f.TeamId)
                .Select(g => new Row
                {
                    TeamId = g.Key,
                    TeamName = _db.Teams.Where(t => t.Id == g.Key).Select(t => t.Name).FirstOrDefault() ?? ("Team #" + g.Key),
                    Count = g.Count(),
                    LastUpdated = g.Max(x => (DateTime?)x.UpdatedAt) ?? g.Max(x => x.CreatedAt)
                })
                .OrderByDescending(x => x.LastUpdated)
                .ToListAsync();

            return View(data);
        }

        // All feedback for a team
        public async Task<IActionResult> Team(int id)
        {
            var teamName = await _db.Teams.Where(t => t.Id == id).Select(t => t.Name).FirstOrDefaultAsync() ?? $"Team #{id}";
            var items = await _db.MentorFeedbacks
                .Where(f => f.TeamId == id)
                .OrderByDescending(f => f.UpdatedAt ?? f.CreatedAt)
                .ToListAsync();

            ViewBag.TeamName = teamName;
            ViewBag.TeamId = id;
            return View(items);
        }

        public class Row
        {
            public int TeamId { get; set; }
            public string TeamName { get; set; } = "";
            public int Count { get; set; }
            public DateTime LastUpdated { get; set; }
        }
    }
}
