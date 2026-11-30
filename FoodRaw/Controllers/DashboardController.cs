using FoodRaw.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace FoodRaw.Controllers; [Authorize(Roles = "Customer")] public class DashboardController(AppDbContext db) : Controller { public async Task<IActionResult> History() => View(await db.Orders.Include(o => o.Restaurant).Include(o => o.Items).ThenInclude(i => i.MenuItem).Where(o => o.CustomerId == User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value).OrderByDescending(o => o.CreatedAt).ToListAsync()); }
