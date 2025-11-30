using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NCTPortal.Data;
using NCTPortal.Models;

namespace NCTPortal.Controllers
{
    [Authorize]
    public class MentorAssignmentsController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _userMgr;
        public MentorAssignmentsController(ApplicationDbContext db, UserManager<ApplicationUser> userMgr){ _db=db; _userMgr=userMgr; }

        [Authorize(Roles="Coordinator")]
        public async Task<IActionResult> Index()
        {
            var list = await _db.MentorAssignments.Include(m=>m.Team).Include(m=>m.Mentor).ToListAsync();
            return View(list);
        }

        [Authorize(Roles="Coordinator")]
        public async Task<IActionResult> Assign(int teamId, string mentorUserId, string? notes)
        {
            _db.MentorAssignments.Add(new MentorAssignment { TeamId = teamId, MentorUserId = mentorUserId, Notes = notes });
            await _db.SaveChangesAsync();
            return RedirectToAction("Index");
        }

        [Authorize(Roles="Mentor")]
        public async Task<IActionResult> MyTeams()
        {
            var me = await _userMgr.GetUserAsync(User);
            var list = await _db.MentorAssignments.Where(x=>x.MentorUserId==me!.Id).Include(x=>x.Team).ToListAsync();
            return View(list);
        }
    }
}
