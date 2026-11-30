using System.ComponentModel.DataAnnotations;
using FoodRaw.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace FoodRaw.Controllers;

public class AccountController(SignInManager<ApplicationUser> signIn, UserManager<ApplicationUser> users) : Controller
{
    [HttpGet]
    public IActionResult Login(string? returnUrl = null) => View(new LoginModel { ReturnUrl = returnUrl });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var user = await users.FindByEmailAsync(model.Email);
        if (user is not null)
        {
            var result = await signIn.PasswordSignInAsync(user, model.Password, false, true);
            if (result.Succeeded)
            {
                HttpContext.Session.Clear();
                return LocalRedirect(model.ReturnUrl ?? "~/");
            }
            ModelState.AddModelError("", result.IsLockedOut ? "Too many failed attempts. Try again later." : "Invalid credentials.");
        }
        else
        {
            ModelState.AddModelError("", "Invalid credentials.");
        }
        return View(model);
    }

    [HttpGet]
    public IActionResult Register() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var user = new ApplicationUser { UserName = model.Email, Email = model.Email, FullName = model.FullName, LockoutEnabled = true };
        var created = await users.CreateAsync(user, model.Password);
        if (!created.Succeeded)
        {
            foreach (var error in created.Errors) ModelState.AddModelError("", error.Description);
            return View(model);
        }
        var role = await users.AddToRoleAsync(user, "Customer");
        if (!role.Succeeded)
        {
            await users.DeleteAsync(user);
            ModelState.AddModelError("", "Registration could not be completed. Please try again.");
            return View(model);
        }
        HttpContext.Session.Clear();
        await signIn.SignInAsync(user, false);
        return RedirectToAction("Index", "Home");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        HttpContext.Session.Clear();
        await signIn.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }
}

public class LoginModel
{
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required, DataType(DataType.Password)] public string Password { get; set; } = "";
    public string? ReturnUrl { get; set; }
}

public class RegisterModel
{
    [Required, StringLength(120)] public string FullName { get; set; } = "";
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required, MinLength(8), DataType(DataType.Password)] public string Password { get; set; } = "";
    [Compare("Password"), DataType(DataType.Password)] public string ConfirmPassword { get; set; } = "";
}
