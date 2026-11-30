using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FoodRaw.Data;
namespace FoodRaw.Controllers; public class HomeController(AppDbContext db) : Controller { public async Task<IActionResult> Index() => View(await db.Restaurants.Include(r => r.MenuItems).ToListAsync()); }
