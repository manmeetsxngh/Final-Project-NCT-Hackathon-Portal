using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NCTPortal.Models;

namespace NCTPortal.Controllers
{
    [Authorize(Roles = "Coordinator")]
    public class UsersController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;

        public UsersController(UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager)
        {
            _userManager = userManager;
            _roleManager = roleManager;
        }

        // GET /Users
        public async Task<IActionResult> Index(string? q = null)
        {
            var users = await _userManager.Users
                .OrderBy(u => u.Email)
                .ToListAsync();

            if (!string.IsNullOrWhiteSpace(q))
            {
                q = q.Trim();
                users = users.Where(u =>
                    (u.Email ?? "").Contains(q, StringComparison.OrdinalIgnoreCase) ||
                    (u.UserName ?? "").Contains(q, StringComparison.OrdinalIgnoreCase)
                ).ToList();
            }

            var rows = new List<UserRowVM>();
            foreach (var u in users)
            {
                var roles = await _userManager.GetRolesAsync(u);
                rows.Add(new UserRowVM
                {
                    Id = u.Id,
                    Email = u.Email ?? "",
                    UserName = u.UserName ?? "",
                    Roles = roles.ToList()
                });
            }

            var allRoles = _roleManager.Roles.Select(r => r.Name!).OrderBy(r => r).ToList();
            return View(new UsersIndexVM { Users = rows, AllRoles = allRoles, Query = q ?? "" });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> AddRole(string userId, string role)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return NotFound();
            if (!await _roleManager.RoleExistsAsync(role)) return BadRequest("Role does not exist.");

            if (!await _userManager.IsInRoleAsync(user, role))
                await _userManager.AddToRoleAsync(user, role);

            return RedirectToAction(nameof(Index));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveRole(string userId, string role)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return NotFound();

            if (await _userManager.IsInRoleAsync(user, role))
                await _userManager.RemoveFromRoleAsync(user, role);

            return RedirectToAction(nameof(Index));
        }

        public class UsersIndexVM
        {
            public List<UserRowVM> Users { get; set; } = new();
            public List<string> AllRoles { get; set; } = new();
            public string Query { get; set; } = "";
        }

        public class UserRowVM
        {
            public string Id { get; set; } = "";
            public string Email { get; set; } = "";
            public string UserName { get; set; } = "";
            public List<string> Roles { get; set; } = new();
        }
    }
}
