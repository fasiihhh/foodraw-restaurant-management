using System.Security.Claims;
using FoodRaw.Data;
using FoodRaw.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FoodRaw.Controllers;

[Authorize(Roles = "Restaurant Owner")]
public class OwnerController(AppDbContext db) : Controller
{
    private string UserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;

    public async Task<IActionResult> Index()
    {
        var restaurants = await db.Restaurants
            .Include(r => r.MenuItems)
            .Include(r => r.Orders).ThenInclude(o => o.Items).ThenInclude(i => i.MenuItem)
            .Where(r => r.OwnerId == UserId)
            .ToListAsync();
        return View(restaurants);
    }

    [HttpGet]
    public async Task<IActionResult> Menu(int restaurantId)
    {
        if (!await Owns(restaurantId)) return Forbid();
        ViewBag.RestaurantId = restaurantId;
        return View(new MenuItemInput());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Menu(int restaurantId, MenuItemInput input)
    {
        if (!await Owns(restaurantId)) return Forbid();
        if (!ModelState.IsValid) { ViewBag.RestaurantId = restaurantId; return View(input); }
        db.MenuItems.Add(new MenuItem { Name = input.Name, Description = input.Description, Price = input.Price, IsAvailable = input.IsAvailable, RestaurantId = restaurantId });
        await db.SaveChangesAsync();
        TempData["Success"] = "Menu item created.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditMenu(int id, MenuItemInput input)
    {
        var item = await db.MenuItems.Include(x => x.Restaurant).SingleOrDefaultAsync(x => x.Id == id);
        if (item is null) return NotFound();
        if (item.Restaurant.OwnerId != UserId) return Forbid();
        if (!ModelState.IsValid) { TempData["Error"] = "Menu item details are invalid."; return RedirectToAction(nameof(Index)); }
        item.Name = input.Name; item.Description = input.Description; item.Price = input.Price; item.IsAvailable = input.IsAvailable;
        await db.SaveChangesAsync();
        TempData["Success"] = "Menu item updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteMenu(int id)
    {
        var item = await db.MenuItems.Include(x => x.Restaurant).SingleOrDefaultAsync(x => x.Id == id);
        if (item is null) return NotFound();
        if (item.Restaurant.OwnerId != UserId) return Forbid();
        item.IsAvailable = false;
        await db.SaveChangesAsync();
        TempData["Success"] = "Menu item deactivated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Status(int id, string status)
    {
        if (!OrderStatuses.IsKnown(status)) return BadRequest("Unknown status.");
        var order = await db.Orders.Include(x => x.Restaurant).SingleOrDefaultAsync(x => x.Id == id && x.Restaurant.OwnerId == UserId);
        if (order is null) return NotFound();
        if (!OrderStatuses.CanMove(order.Status, status)) return BadRequest("Invalid order transition.");
        var changed = await db.Orders.Where(x => x.Id == id && x.Status == order.Status && x.ConcurrencyToken == order.ConcurrencyToken)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, status).SetProperty(x => x.ConcurrencyToken, x => x.ConcurrencyToken + 1));
        if (changed != 1) return Conflict("The order changed. Refresh and try again.");
        TempData["Success"] = "Order status updated.";
        return RedirectToAction(nameof(Index));
    }

    private Task<bool> Owns(int id) => db.Restaurants.AnyAsync(x => x.Id == id && x.OwnerId == UserId);
}
