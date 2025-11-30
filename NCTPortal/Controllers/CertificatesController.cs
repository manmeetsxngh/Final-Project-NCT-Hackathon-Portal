using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NCTPortal.Data;
using NCTPortal.Models;

namespace NCTPortal.Controllers
{
    [Authorize]
    public class CertificatesController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;

        public CertificatesController(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
        {
            _db = db;
            _userManager = userManager;
        }

        // ----------------------------------------------------
        // Personal participation certificate for logged-in user
        // ----------------------------------------------------
        public async Task<IActionResult> My()
        {
            var me = await _userManager.GetUserAsync(User);
            if (me == null)
                return RedirectToPage("/Account/Login", new { area = "Identity" });

            var roles = await _userManager.GetRolesAsync(me);

            var role =
                roles.Contains("Coordinator") ? "Coordinator" :
                roles.Contains("Judge") ? "Judge" :
                roles.Contains("Mentor") ? "Mentor" :
                roles.Contains("Student") ? "Student" :
                "Participant";

            // -------- Extract a nice name from email ----------
            string email = me.Email ?? me.UserName ?? "participant@nct.test";
            string raw = email.Split('@')[0];    // part before @

            // replace separators with space
            raw = raw.Replace('.', ' ')
                     .Replace('_', ' ')
                     .Trim();

            // strip trailing digits (john23 -> john)
            raw = new string(raw.TakeWhile(c => !char.IsDigit(c)).ToArray());

            // Capitalize each word (john singh -> John Singh)
            var parts = raw
                .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Select(w => char.ToUpper(w[0]) + w.Substring(1).ToLower())
                .ToList();

            var niceName = string.Join(" ", parts);

            if (string.IsNullOrWhiteSpace(niceName))
                niceName = me.UserName ?? "Participant";

            ViewBag.PersonName = niceName;
            ViewBag.Role = role;
            ViewBag.EventName = "Hackathon";
            ViewBag.EventDate = DateTime.UtcNow.ToString("yyyy-MM-dd");

            return View(); // Views/Certificates/My.cshtml
        }

        // ----------------------------------------------------
        // Team award certificate with auto-computed rank
        // URL: /Certificates/Team/5
        // ----------------------------------------------------
        [AllowAnonymous]
        public async Task<IActionResult> Team(int id)
        {
            var team = await _db.Teams.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id);
            if (team == null)
                return NotFound();

            // Pull rubric criteria & weights
            var criteria = await _db.RubricCriteria.AsNoTracking().ToListAsync();
            var critMap = criteria.ToDictionary(c => c.Id, c => (max: c.MaxScore, w: c.Weight));
            var maxPossible = Math.Max(1.0, criteria.Sum(c => c.Weight));

            // All judge scores
            var allScores = await _db.JudgeScores.AsNoTracking().ToListAsync();

            // Compute normalized totals per team
            var grouped = allScores
                .GroupBy(s => s.TeamId)
                .Select(g =>
                {
                    var totalsByJudge = g.GroupBy(x => x.JudgeUserId)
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

                    var total = totalsByJudge.Count > 0 ? totalsByJudge.Average() : 0;
                    return new { TeamId = g.Key, Total = total };
                })
                .ToList();

            // Include teams with zero scores so ranks are consistent
            var teamIds = await _db.Teams.Select(t => t.Id).ToListAsync();
            foreach (var tid in teamIds)
            {
                if (!grouped.Any(x => x.TeamId == tid))
                    grouped.Add(new { TeamId = tid, Total = 0.0 });
            }

            var ranked = grouped
                .OrderByDescending(r => r.Total)
                .ThenBy(r => r.TeamId)
                .ToList();

            var my = ranked.First(x => x.TeamId == id);
            var rank = ranked.FindIndex(x => x.TeamId == id) + 1;
            var pct = Math.Max(0, Math.Min(1.0, my.Total / maxPossible));
            var percent = Math.Round(pct * 100, 1);

            ViewBag.TeamName = team.Name;
            ViewBag.Rank = rank;
            ViewBag.Score = my.Total;
            ViewBag.Percent = percent;
            ViewBag.EventName = "NCT Hackathon";
            ViewBag.EventDate = DateTime.UtcNow.ToString("yyyy-MM-dd");

            return View(); // Views/Certificates/Team.cshtml
        }
    }
}
