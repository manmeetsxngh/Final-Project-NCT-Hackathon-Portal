using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NCTPortal.Data;
using NCTPortal.Models;
using NCTPortal.Models.Options;

namespace NCTPortal.Controllers
{
    [Authorize(Roles = "Judge")]
    public class JudgingController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _userMgr;
        private readonly IEmailSender _email;
        private readonly IOptions<EmailSettings> _emailCfg;

        public JudgingController(
            ApplicationDbContext db,
            UserManager<ApplicationUser> userMgr,
            IEmailSender email,
            IOptions<EmailSettings> emailCfg)
        {
            _db = db;
            _userMgr = userMgr;
            _email = email;
            _emailCfg = emailCfg;
        }

        // -----------------------------
        // Queue: list teams to judge
        // -----------------------------
        public async Task<IActionResult> Queue()
        {
            var teams = await _db.Teams
                .Include(t => t.Submissions)
                .OrderBy(t => t.Name)
                .ToListAsync();

            // Optional: show my progress
            var me = await _userMgr.GetUserAsync(User);
            var myScores = await _db.JudgeScores
                .Where(s => s.JudgeUserId == me!.Id)
                .GroupBy(s => s.TeamId)
                .Select(g => new { TeamId = g.Key, Count = g.Count() })
                .ToListAsync();
            ViewBag.MyProgress = myScores.ToDictionary(x => x.TeamId, x => x.Count);

            return View(teams);
        }

        // ------------------------------------
        // Score a single team (uses active rubric)
        // ------------------------------------
        public async Task<IActionResult> ScoreTeam(int id, string? round)
        {
            var team = await _db.Teams
                .Include(t => t.Submissions)
                .FirstOrDefaultAsync(t => t.Id == id);
            if (team == null) return NotFound();

            var rubric = await _db.Rubrics
                .Include(r => r.Criteria)
                .Where(r => r.IsActive)
                .OrderByDescending(r => r.Id)
                .FirstOrDefaultAsync();
            if (rubric == null) return Content("No active rubric configured.");

            var judge = await _userMgr.GetUserAsync(User);

            var myScores = await _db.JudgeScores
                .Where(s => s.TeamId == id && s.JudgeUserId == judge!.Id && s.Round == round)
                .ToListAsync();

            ViewBag.Rubric = rubric;
            ViewBag.MyScores = myScores;
            ViewBag.Round = round;

            return View(team);
        }

        // ---------------------------------------------------------
        // Submit scores for all criteria (create or update per cid)
        // ---------------------------------------------------------
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitScores(int teamId, string? round, int[] criterionId, int[] score, string[]? comment)
        {
            if (criterionId == null || score == null || criterionId.Length != score.Length)
            {
                TempData["Msg"] = "Invalid rubric submission.";
                return RedirectToAction(nameof(ScoreTeam), new { id = teamId, round });
            }

            var judge = await _userMgr.GetUserAsync(User);
            if (judge == null) return Unauthorized();

            for (int i = 0; i < criterionId.Length; i++)
            {
                var cid = criterionId[i];
                var scVal = Math.Max(0, score[i]);
                var cmt = (comment != null && comment.Length > i) ? comment[i] : null;

                var existing = await _db.JudgeScores
                    .FirstOrDefaultAsync(x =>
                        x.TeamId == teamId &&
                        x.RubricCriterionId == cid &&
                        x.JudgeUserId == judge.Id &&
                        x.Round == round);

                if (existing == null)
                {
                    _db.JudgeScores.Add(new JudgeScore
                    {
                        TeamId = teamId,
                        RubricCriterionId = cid,
                        JudgeUserId = judge.Id,
                        Score = scVal,
                        Comment = cmt,
                        Round = round,
                        CreatedAt = DateTime.UtcNow
                    });
                }
                else
                {
                    existing.Score = scVal;
                    existing.Comment = cmt;
                }
            }

            await _db.SaveChangesAsync();

            // Notify coordinator inbox (optional)
            var to = _emailCfg.Value.CoordinatorInbox;
            if (!string.IsNullOrWhiteSpace(to))
            {
                var teamName = await _db.Teams
                    .Where(t => t.Id == teamId)
                    .Select(t => t.Name)
                    .FirstOrDefaultAsync() ?? $"Team #{teamId}";

                var html = $@"<p>Judge <strong>{judge.Email}</strong> submitted/updated scores for <strong>{teamName}</strong>.</p>
                              <p>Round: {(string.IsNullOrWhiteSpace(round) ? "-" : round)}</p>";
                await _email.SendEmailAsync(to, $"Scores submitted – {teamName}", html);
            }

            TempData["Msg"] = "Scores saved.";
            return RedirectToAction(nameof(Queue));
        }

        // -----------------------------
        // Feedback (GET): write/edit
        // -----------------------------
        public async Task<IActionResult> Feedback(int teamId, string? round)
        {
            var team = await _db.Teams.FirstOrDefaultAsync(t => t.Id == teamId);
            if (team == null) return NotFound();

            var judge = await _userMgr.GetUserAsync(User);
            var fb = await _db.JudgeFeedbacks
                .FirstOrDefaultAsync(x =>
                    x.TeamId == teamId &&
                    x.JudgeUserId == judge!.Id &&
                    x.Round == round);

            ViewBag.TeamName = team.Name;
            ViewBag.Round = round;
            return View(fb ?? new JudgeFeedback { TeamId = teamId, Round = round });
        }

        // -----------------------------
        // Feedback (POST): save
        // -----------------------------
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Feedback(int teamId, string? round, string? title, string comment)
        {
            var judge = await _userMgr.GetUserAsync(User);
            if (judge == null) return Unauthorized();

            if (string.IsNullOrWhiteSpace(comment))
            {
                TempData["Msg"] = "Comment cannot be empty.";
                return RedirectToAction(nameof(Feedback), new { teamId, round });
            }

            var existing = await _db.JudgeFeedbacks
                .FirstOrDefaultAsync(x =>
                    x.TeamId == teamId &&
                    x.JudgeUserId == judge.Id &&
                    x.Round == round);

            if (existing == null)
            {
                _db.JudgeFeedbacks.Add(new JudgeFeedback
                {
                    TeamId = teamId,
                    Round = round,
                    JudgeUserId = judge.Id,
                    Title = title,
                    Comment = comment.Trim(),
                    CreatedAt = DateTime.UtcNow
                });
            }
            else
            {
                existing.Title = title;
                existing.Comment = comment.Trim();
                existing.UpdatedAt = DateTime.UtcNow;
            }

            await _db.SaveChangesAsync();
            TempData["Msg"] = "Feedback saved.";
            return RedirectToAction(nameof(Queue));
        }
    }
}
