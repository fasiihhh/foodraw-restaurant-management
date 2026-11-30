using System.Security.Claims;
using System.Text.Json;
using FoodRaw.Data;
using FoodRaw.Models;
using FoodRaw.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FoodRaw.Controllers;

[Authorize(Roles = "Customer")]
public class CartController(AppDbContext db, CheckoutService checkout) : Controller
{
    private const string CartKey = "Cart";
    private const string CheckoutKey = "CheckoutKey";

    private List<CartLine> Cart => JsonSerializer.Deserialize<List<CartLine>>(
        HttpContext.Session.GetString(CartKey) ?? "[]") ?? [];

    private void SaveCart(List<CartLine> cart) => HttpContext.Session.SetString(CartKey, JsonSerializer.Serialize(cart));

    private void RefreshCheckoutKey() => HttpContext.Session.SetString(CheckoutKey, Guid.NewGuid().ToString("N"));

    public IActionResult Index()
    {
        var key = HttpContext.Session.GetString(CheckoutKey);
        if (string.IsNullOrWhiteSpace(key))
        {
            key = Guid.NewGuid().ToString("N");
            HttpContext.Session.SetString(CheckoutKey, key);
        }

        return View(new CartPageModel { Lines = Cart, CheckoutKey = key });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int id)
    {
        var item = await db.MenuItems.SingleOrDefaultAsync(x => x.Id == id && x.IsAvailable);
        if (item is null) return NotFound();

        var cart = Cart;
        var line = cart.FirstOrDefault(x => x.MenuItemId == id);
        var changed = false;
        if (line is null)
        {
            cart.Add(new CartLine { MenuItemId = id, Name = item.Name, Quantity = 1, Price = item.Price });
            changed = true;
        }
        else if (line.Quantity < 50)
        {
            line.Quantity++;
            changed = true;
        }

        SaveCart(cart);
        if (changed) RefreshCheckoutKey();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Update(int id, int quantity)
    {
        var cart = Cart;
        var line = cart.SingleOrDefault(x => x.MenuItemId == id);
        if (line is null) return NotFound();
        if (quantity is < 1 or > 50)
        {
            TempData["Error"] = "Quantity must be between 1 and 50.";
            return RedirectToAction(nameof(Index));
        }

        if (line.Quantity != quantity)
        {
            line.Quantity = quantity;
            RefreshCheckoutKey();
        }
        SaveCart(cart);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Remove(int id)
    {
        var cart = Cart;
        var removed = cart.RemoveAll(x => x.MenuItemId == id);
        SaveCart(cart);
        if (removed > 0) RefreshCheckoutKey();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Checkout(string checkoutKey)
    {
        var sessionKey = HttpContext.Session.GetString(CheckoutKey);
        if (string.IsNullOrWhiteSpace(sessionKey) || !string.Equals(sessionKey, checkoutKey, StringComparison.Ordinal))
        {
            TempData["Error"] = "This checkout form has expired. Please refresh your cart.";
            return RedirectToAction(nameof(Index));
        }

        var customerId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var cart = Cart;
        var result = await checkout.PlaceAsync(
            customerId,
            cart.Select(x => new CartRequestLine(x.MenuItemId, x.Quantity)).ToArray(),
            checkoutKey);
        if (!result.Succeeded)
        {
            TempData["Error"] = result.Message;
            return RedirectToAction(nameof(Index));
        }

        SaveCart([]);
        HttpContext.Session.Remove(CheckoutKey);
        TempData["Success"] = result.Message;
        return RedirectToAction("History", "Dashboard");
    }
}

public class CartLine
{
    public int MenuItemId { get; set; }
    public string Name { get; set; } = "";
    public decimal Price { get; set; }
    public int Quantity { get; set; }
}
