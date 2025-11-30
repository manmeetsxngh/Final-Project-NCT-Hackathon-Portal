using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NCTPortal.Data;
using NCTPortal.Models;
using NCTPortal.Models.ViewModels;

namespace NCTPortal.Controllers
{
    [Authorize(Roles = "Coordinator")]
    public class RubricsController : Controller
    {
        private readonly ApplicationDbContext _db;
        public RubricsController(ApplicationDbContext db) { _db = db; }

        // List all rubrics
        public async Task<IActionResult> Index()
        {
            var rubrics = await _db.Rubrics
                .Include(r => r.Criteria)
                .OrderByDescending(r => r.IsActive)
                .ThenBy(r => r.Name)
                .ToListAsync();
            return View(rubrics);
        }

        // Create (GET)
        public IActionResult Create()
        {
            var vm = new RubricEditVm
            {
                Name = "New Rubric",
                IsActive = false,
                Criteria = new List<RubricEditVm.CriterionVm> {
                    new() { Name = "Innovation", MaxScore = 10, Weight = 1.0 },
                    new() { Name = "Impact", MaxScore = 10, Weight = 1.0 },
                }
            };
            return View("Edit", vm); // reuse Edit view
        }

        // Edit (GET)
        public async Task<IActionResult> Edit(int id)
        {
            var r = await _db.Rubrics.Include(x => x.Criteria).FirstOrDefaultAsync(x => x.Id == id);
            if (r == null) return NotFound();

            var vm = new RubricEditVm
            {
                Id = r.Id,
                Name = r.Name,
                IsActive = r.IsActive,
                Criteria = r.Criteria
                    .OrderBy(c => c.Id)
                    .Select(c => new RubricEditVm.CriterionVm
                    {
                        Id = c.Id,
                        Name = c.Name,
                        MaxScore = c.MaxScore,
                        Weight = c.Weight
                    }).ToList()
            };
            return View(vm);
        }

        // Save (POST) for both Create & Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Save(RubricEditVm vm)
        {
            if (string.IsNullOrWhiteSpace(vm.Name))
                ModelState.AddModelError(nameof(vm.Name), "Name is required.");

            if (!ModelState.IsValid)
                return View("Edit", vm);

            Rubric entity;
            if (vm.Id == 0)
            {
                entity = new Rubric { Name = vm.Name, IsActive = vm.IsActive };
                _db.Rubrics.Add(entity);
                await _db.SaveChangesAsync(); // get Id
            }
            else
            {
                entity = await _db.Rubrics.Include(r => r.Criteria).FirstAsync(r => r.Id == vm.Id);
                entity.Name = vm.Name;
                entity.IsActive = vm.IsActive;
            }

            // Upsert criteria
            var incomingIds = vm.Criteria.Where(c => c.Id != 0).Select(c => c.Id).ToHashSet();
            var toRemove = entity.Criteria.Where(c => !incomingIds.Contains(c.Id)).ToList();
            foreach (var del in toRemove) _db.RubricCriteria.Remove(del);

            foreach (var c in vm.Criteria)
            {
                if (c.Id == 0)
                {
                    entity.Criteria.Add(new RubricCriterion
                    {
                        Name = c.Name,
                        MaxScore = c.MaxScore,
                        Weight = c.Weight
                    });
                }
                else
                {
                    var ec = entity.Criteria.First(x => x.Id == c.Id);
                    ec.Name = c.Name;
                    ec.MaxScore = c.MaxScore;
                    ec.Weight = c.Weight;
                }
            }

            await _db.SaveChangesAsync();
            TempData["Msg"] = "Rubric saved.";
            return RedirectToAction(nameof(Index));
        }

        // Set active (only one active at a time)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Activate(int id)
        {
            var rubrics = await _db.Rubrics.ToListAsync();
            foreach (var r in rubrics) r.IsActive = (r.Id == id);
            await _db.SaveChangesAsync();
            TempData["Msg"] = "Active rubric updated.";
            return RedirectToAction(nameof(Index));
        }

        // Delete rubric (allowed even if active; we just clear active)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var r = await _db.Rubrics.Include(x => x.Criteria).FirstOrDefaultAsync(x => x.Id == id);
            if (r == null) return NotFound();

            _db.RubricCriteria.RemoveRange(r.Criteria);
            _db.Rubrics.Remove(r);
            await _db.SaveChangesAsync();

            TempData["Msg"] = "Rubric deleted.";
            return RedirectToAction(nameof(Index));
        }
    }
}
