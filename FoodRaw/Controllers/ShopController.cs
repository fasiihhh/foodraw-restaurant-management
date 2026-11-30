using FoodRaw.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace FoodRaw.Controllers; public class ShopController(AppDbContext db) : Controller { public async Task<IActionResult> Index() => View(await db.Restaurants.Include(r => r.MenuItems).ToListAsync()); public async Task<IActionResult> Menu(int id) => View(await db.Restaurants.Include(r => r.MenuItems).SingleOrDefaultAsync(r => r.Id == id)); }
