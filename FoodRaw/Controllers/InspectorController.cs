using FoodRaw.Data;
using FoodRaw.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace FoodRaw.Controllers;

[Authorize(Roles = "Hygiene Inspector")]
public class InspectorController(AppDbContext db) : Controller
{
    public async Task<IActionResult> Index() { var model = await db.Restaurants.Include(r => r.HygieneReports).OrderBy(r => r.Name).ToListAsync(); return View(model); }
    [HttpPost, ValidateAntiForgeryToken] public async Task<IActionResult> Report(InspectionReportInput input) { if (!ModelState.IsValid) { TempData["Error"] = "Score must be 0–100 and comments are required."; return RedirectToAction(nameof(Index)); } if (!await db.Restaurants.AnyAsync(x => x.Id == input.RestaurantId)) { TempData["Error"] = "Restaurant not found."; return RedirectToAction(nameof(Index)); } db.HygieneReports.Add(new HygieneReport { RestaurantId = input.RestaurantId, Score = input.Score, Comments = input.Comments.Trim(), InspectorId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value, InspectionDate = DateTime.UtcNow }); await db.SaveChangesAsync(); TempData["Success"] = "Fictional demonstration report saved."; return RedirectToAction(nameof(Index)); }
}
