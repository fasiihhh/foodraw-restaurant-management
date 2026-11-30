using System.Security.Claims;
using FoodRaw.Data;
using FoodRaw.Models;
using FoodRaw.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FoodRaw.Controllers;

[Authorize(Roles = "Administrator")]
public class AdminController(
    AppDbContext db,
    UserManager<ApplicationUser> users,
    RoleManager<IdentityRole> roles,
    SignInManager<ApplicationUser> signIn,
    AdminRoleService roleService) : Controller
{
    public async Task<IActionResult> Index()
    {
        return View(await db.Restaurants.Include(r => r.Owner).ToListAsync());
    }

    public async Task<IActionResult> Users()
    {
        var list = await users.Users.OrderBy(x => x.Email).ToListAsync();
        ViewBag.Roles = await roles.Roles.Select(x => x.Name!).ToListAsync();
        var result = new List<AdminUserRow>();
        foreach (var user in list)
        {
            result.Add(new AdminUserRow(user.Id, user.Email ?? "", user.FullName, string.Join(", ", await users.GetRolesAsync(user))));
        }
        return View(result);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignRole(string userId, string role)
    {
        var result = await roleService.ChangeRoleAsync(userId, role);
        if (!result.Succeeded)
        {
            TempData["Error"] = result.Message;
            return RedirectToAction(nameof(Users));
        }

        var user = await users.FindByIdAsync(userId);
        if (user is not null)
        {
            await users.UpdateSecurityStampAsync(user);
            if (user.Id == User.FindFirstValue(ClaimTypes.NameIdentifier)) await signIn.RefreshSignInAsync(user);
        }
        TempData["Success"] = result.Message;
        return RedirectToAction(nameof(Users));
    }

    [HttpGet]
    public IActionResult Restaurant() => View(new RestaurantInput());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Restaurant(RestaurantInput input)
    {
        if (!await ValidateOwnerAsync(input.OwnerId)) return View(input);
        if (!ModelState.IsValid) return View(input);
        db.Restaurants.Add(new Restaurant { Name = input.Name, Address = input.Address, District = input.District, OwnerId = input.OwnerId });
        await db.SaveChangesAsync();
        TempData["Success"] = "Restaurant created.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> EditRestaurant(int id)
    {
        var restaurant = await db.Restaurants.FindAsync(id);
        return restaurant is null ? NotFound() : View(new RestaurantInput { Name = restaurant.Name, Address = restaurant.Address, District = restaurant.District, OwnerId = restaurant.OwnerId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditRestaurant(int id, RestaurantInput input)
    {
        var restaurant = await db.Restaurants.FindAsync(id);
        if (restaurant is null) return NotFound();
        if (!await ValidateOwnerAsync(input.OwnerId) || !ModelState.IsValid) return View(input);
        restaurant.Name = input.Name;
        restaurant.Address = input.Address;
        restaurant.District = input.District;
        restaurant.OwnerId = input.OwnerId;
        await db.SaveChangesAsync();
        TempData["Success"] = "Restaurant updated.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<bool> ValidateOwnerAsync(string? ownerId)
    {
        if (string.IsNullOrWhiteSpace(ownerId)) return true;
        var owner = await users.FindByIdAsync(ownerId);
        if (owner is null || !await users.IsInRoleAsync(owner, "Restaurant Owner"))
        {
            ModelState.AddModelError(nameof(RestaurantInput.OwnerId), "Selected user is not a restaurant owner.");
            return false;
        }
        return true;
    }
}

public sealed record AdminUserRow(string Id, string Email, string FullName, string Roles);
