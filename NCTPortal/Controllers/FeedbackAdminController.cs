using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NCTPortal.Data;

namespace NCTPortal.Controllers
{
    [Authorize(Roles = "Coordinator")]
    public class FeedbackAdminController : Controller
    {
        private readonly ApplicationDbContext _db;
        public FeedbackAdminController(ApplicationDbContext db) { _db = db; }

        // List teams with feedback counts
        public async Task<IActionResult> Index()
        {
            var data = await _db.JudgeFeedbacks
                .GroupBy(f => f.TeamId)
                .Select(g => new TeamRow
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

        // View feedback for a single team
        public async Task<IActionResult> Team(int id)
        {
            var teamName = await _db.Teams.Where(t => t.Id == id).Select(t => t.Name).FirstOrDefaultAsync() ?? $"Team #{id}";
            var items = await _db.JudgeFeedbacks
                .Where(f => f.TeamId == id)
                .OrderBy(f => f.Round)
                .ThenByDescending(f => f.UpdatedAt ?? f.CreatedAt)
                .ToListAsync();

            ViewBag.TeamName = teamName;
            ViewBag.TeamId = id;
            return View(items);
        }

        public class TeamRow
        {
            public int TeamId { get; set; }
            public string TeamName { get; set; } = "";
            public int Count { get; set; }
            public DateTime LastUpdated { get; set; }
        }
    }
}
