using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NCTPortal.Data;

namespace NCTPortal.Controllers
{
    // NOTE: Do NOT authorize the whole controller anymore.
    public class ReportsController : Controller
    {
        private readonly ApplicationDbContext _db;
        public ReportsController(ApplicationDbContext db) { _db = db; }

        /// <summary>
        /// Public leaderboard (no login required).
        /// Friendly route: /Leaderboard
        /// </summary>
        [AllowAnonymous]
        [HttpGet("/Leaderboard")]
        public async Task<IActionResult> Leaderboard(double varianceThreshold = 0.35)
        {
            // pull once
            var criteria = await _db.RubricCriteria.AsNoTracking().ToListAsync();
            var critMap = criteria.ToDictionary(c => c.Id, c => (max: c.MaxScore, w: c.Weight));

            // load all scores + team names in one go to avoid N+1
            var raw = await _db.JudgeScores
                .AsNoTracking()
                .Select(s => new
                {
                    s.TeamId,
                    s.JudgeUserId,
                    s.RubricCriterionId,
                    s.Score,
                })
                .ToListAsync();

            var teamNames = await _db.Teams
                .AsNoTracking()
                .Select(t => new { t.Id, t.Name })
                .ToDictionaryAsync(t => t.Id, t => t.Name);

            var byTeam = raw.GroupBy(s => s.TeamId);

            var results = new List<LeaderRow>();
            foreach (var g in byTeam)
            {
                var totalsByJudge = g
                    .GroupBy(x => x.JudgeUserId)
                    .Select(jg =>
                    {
                        double sum = 0;
                        foreach (var s in jg)
                        {
                            if (!critMap.TryGetValue(s.RubricCriterionId, out var c)) continue;
                            var ratio = (double)s.Score / Math.Max(1, c.max);
                            sum += ratio * c.w;
                        }
                        return sum;
                    })
                    .ToList();

                var overall = totalsByJudge.Count > 0 ? totalsByJudge.Average() : 0;

                double variance = 0;
                if (totalsByJudge.Count >= 2)
                {
                    var mean = overall;
                    var ss = totalsByJudge.Sum(v => (v - mean) * (v - mean));
                    variance = Math.Sqrt(ss / (totalsByJudge.Count - 1));
                }

                results.Add(new LeaderRow
                {
                    TeamId = g.Key,
                    TeamName = teamNames.TryGetValue(g.Key, out var name) ? name : $"Team #{g.Key}",
                    Total = overall,
                    JudgeCount = totalsByJudge.Count,
                    Variance = variance,
                    Flagged = variance >= varianceThreshold
                });
            }

            results = results.OrderByDescending(r => r.Total).ToList();
            return View(results);
        }

        // Put any coordinator-only reports **below** with explicit authorization, e.g.:
        [Authorize(Roles = "Coordinator")]
        public IActionResult SomeStaffOnlyReport() => View();

        public class LeaderRow
        {
            public int TeamId { get; set; }
            public string TeamName { get; set; } = "";
            public double Total { get; set; }
            public int JudgeCount { get; set; }
            public double Variance { get; set; }
            public bool Flagged { get; set; }
        }
    }
}
