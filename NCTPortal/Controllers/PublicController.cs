using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NCTPortal.Data;

namespace NCTPortal.Controllers
{
    // Public endpoints (no login required)
    [AllowAnonymous]
    public class PublicController : Controller
    {
        private readonly ApplicationDbContext _db;
        public PublicController(ApplicationDbContext db) { _db = db; }

        // GET /Public/Leaderboard
        public async Task<IActionResult> Leaderboard()
        {
            // pull criteria once (for max + weight normalization)
            var criteria = await _db.RubricCriteria.AsNoTracking().ToListAsync();
            var critMap = criteria.ToDictionary(c => c.Id, c => (max: c.MaxScore, w: c.Weight));

            // group judge scores by team
            var raw = await _db.JudgeScores.AsNoTracking().ToListAsync();
            var byTeam = raw.GroupBy(s => s.TeamId);

            var results = new List<PublicLeaderRow>();
            foreach (var g in byTeam)
            {
                // per-judge totals first (weighted normalized)
                var totalsByJudge = g.GroupBy(x => x.JudgeUserId).Select(jg =>
                {
                    double sum = 0;
                    foreach (var s in jg)
                    {
                        if (!critMap.TryGetValue(s.RubricCriterionId, out var c)) continue;
                        var ratio = (double)s.Score / Math.Max(1, c.max);
                        sum += ratio * c.w;
                    }
                    return sum;
                }).ToList();

                var overall = totalsByJudge.Count > 0 ? totalsByJudge.Average() : 0;

                results.Add(new PublicLeaderRow
                {
                    TeamId = g.Key,
                    TeamName = _db.Teams.Where(t => t.Id == g.Key).Select(t => t.Name).FirstOrDefault() ?? $"Team #{g.Key}",
                    Total = overall,
                    JudgeCount = totalsByJudge.Count
                });
            }

            // If no scores yet, also include teams (score 0) so the board isn’t empty
            if (!results.Any())
            {
                var allTeams = await _db.Teams.AsNoTracking().OrderBy(t => t.Name).ToListAsync();
                foreach (var t in allTeams)
                {
                    results.Add(new PublicLeaderRow
                    {
                        TeamId = t.Id,
                        TeamName = t.Name,
                        Total = 0,
                        JudgeCount = 0
                    });
                }
            }

            // sort + rank
            var ranked = results.OrderByDescending(r => r.Total)
                                .ThenBy(r => r.TeamName)
                                .ToList();

            // compute max possible score (sum of weights) for scale
            var maxPossible = criteria.Sum(c => c.Weight);
            ViewBag.MaxPossible = maxPossible <= 0 ? 1.0 : maxPossible;

            return View(ranked);
        }

        public class PublicLeaderRow
        {
            public int TeamId { get; set; }
            public string TeamName { get; set; } = "";
            public double Total { get; set; }
            public int JudgeCount { get; set; }
        }
    }
}
