using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NCTPortal.Data;
using NCTPortal.Models;

namespace NCTPortal.Controllers
{
    [Authorize]
    public class TeamsController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _userMgr;

        public TeamsController(ApplicationDbContext db, UserManager<ApplicationUser> userMgr)
        {
            _db = db; _userMgr = userMgr;
        }

        // -------------------- SEE ALL TEAMS (everyone who needs to) --------------------
        [Authorize(Roles = "Student,Coordinator,Judge,Mentor")]
        public async Task<IActionResult> Index()
        {
            var teams = await _db.Teams
                .Include(t => t.Members)
                    .ThenInclude(m => m.User)
                .ToListAsync();

            if (User.IsInRole("Student"))
            {
                var me = await _userMgr.GetUserAsync(User);
                if (me == null) return Unauthorized();

                ViewBag.MyTeamId = await _db.TeamMembers
                    .Where(m => m.UserId == me.Id)
                    .Select(m => (int?)m.TeamId)
                    .FirstOrDefaultAsync();
            }
            else
            {
                ViewBag.MyTeamId = null;
            }

            return View(teams);
        }

        // -------------------- STUDENT: MY TEAM --------------------
        [Authorize(Roles = "Student")]
        [HttpGet]
        public async Task<IActionResult> Mine()
        {
            var me = await _userMgr.GetUserAsync(User);
            if (me == null) return Unauthorized();

            var myTeamId = await _db.TeamMembers
                .Where(tm => tm.UserId == me.Id)
                .Select(tm => (int?)tm.TeamId)
                .FirstOrDefaultAsync();

            Team? team = null;
            if (myTeamId.HasValue)
            {
                team = await _db.Teams
                    .Include(t => t.Members).ThenInclude(m => m.User)
                    .FirstOrDefaultAsync(t => t.Id == myTeamId.Value);
            }

            return View("Mine", team); // null => view should show "not in a team" state
        }

        // -------------------- STUDENT: CREATE --------------------
        [Authorize(Roles = "Student")]
        public IActionResult Create() => View();

        [HttpPost, Authorize(Roles = "Student"), ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(string name, string? track, string? college)
        {
            var me = await _userMgr.GetUserAsync(User);
            if (me == null) return Unauthorized();

            var already = await _db.TeamMembers.AnyAsync(x => x.UserId == me.Id);
            if (already)
            {
                TempData["Msg"] = "You are already in a team. Leave it first to create another.";
                return RedirectToAction(nameof(Mine));
            }

            var team = new Team { Name = name, Track = track, College = college, LeaderUserId = me.Id };
            _db.Teams.Add(team);
            await _db.SaveChangesAsync();

            _db.TeamMembers.Add(new TeamMember { TeamId = team.Id, UserId = me.Id, IsCaptain = true });
            await _db.SaveChangesAsync();

            return RedirectToAction(nameof(Mine));
        }

        // -------------------- STUDENT: JOIN --------------------
        [HttpPost, Authorize(Roles = "Student"), ValidateAntiForgeryToken]
        public async Task<IActionResult> Join(int id, int? teamId)  // accepts id or teamId
        {
            var me = await _userMgr.GetUserAsync(User);
            if (me == null) return Unauthorized();

            var tid = teamId ?? id;
            if (tid <= 0)
            {
                TempData["Msg"] = "Team not specified.";
                return RedirectToAction(nameof(Mine));
            }

            var existing = await _db.TeamMembers.FirstOrDefaultAsync(x => x.UserId == me.Id);
            if (existing != null)
            {
                TempData["Msg"] = "You are already in a team. Leave it first to join another.";
                return RedirectToAction(nameof(Mine));
            }

            var team = await _db.Teams.FindAsync(tid);
            if (team == null)
            {
                TempData["Msg"] = "Team not found.";
                return RedirectToAction(nameof(Mine));
            }

            _db.TeamMembers.Add(new TeamMember { TeamId = tid, UserId = me.Id, IsCaptain = false });
            await _db.SaveChangesAsync();

            TempData["Msg"] = $"Joined {team.Name}.";
            return RedirectToAction(nameof(Mine));
        }

        // -------------------- STUDENT: LEAVE --------------------
        [HttpPost, Authorize(Roles = "Student"), ValidateAntiForgeryToken]
        public async Task<IActionResult> Leave(int id, int? teamId)  // accepts id or teamId
        {
            var me = await _userMgr.GetUserAsync(User);
            if (me == null) return Unauthorized();

            var tid = teamId ?? id;
            if (tid <= 0)
            {
                TempData["Msg"] = "Team not specified.";
                return RedirectToAction(nameof(Mine));
            }

            var membership = await _db.TeamMembers
                .FirstOrDefaultAsync(x => x.TeamId == tid && x.UserId == me.Id);

            if (membership == null)
            {
                TempData["Msg"] = "You are not a member of this team.";
                return RedirectToAction(nameof(Mine));
            }

            // If captain, allow leaving only when no other members OR delete empty team after leave
            var isLastMember = !await _db.TeamMembers.AnyAsync(x => x.TeamId == tid && x.UserId != me.Id);

            _db.TeamMembers.Remove(membership);
            await _db.SaveChangesAsync();

            if (membership.IsCaptain && isLastMember)
            {
                var team = await _db.Teams.FindAsync(tid);
                if (team != null)
                {
                    _db.Teams.Remove(team); // optional: delete empty team
                    await _db.SaveChangesAsync();
                }
            }

            TempData["Msg"] = "You left the team.";
            return RedirectToAction(nameof(Mine)); // no route -> forces a fresh re-query
        }
    }
}
