using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FoodRaw.Data;

public static class SeedData
{
    public static async Task InitializeAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();
        var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in new[] { "Administrator", "Restaurant Owner", "Customer", "Hygiene Inspector" })
        {
            if (await roles.RoleExistsAsync(role)) continue;
            var created = await roles.CreateAsync(new IdentityRole(role));
            if (!created.Succeeded) throw new InvalidOperationException(string.Join(";", created.Errors.Select(x => x.Description)));
        }

        var users = services.GetRequiredService<UserManager<ApplicationUser>>();
        var bootstrapEmail = Environment.GetEnvironmentVariable("FOODRAW_ADMIN_EMAIL");
        var bootstrapPassword = Environment.GetEnvironmentVariable("FOODRAW_ADMIN_PASSWORD");
        var administrators = await users.GetUsersInRoleAsync("Administrator");
        if (!string.IsNullOrWhiteSpace(bootstrapEmail) && !string.IsNullOrWhiteSpace(bootstrapPassword) && administrators.Count == 0)
        {
            if (await users.FindByEmailAsync(bootstrapEmail) is not null)
            {
                throw new InvalidOperationException("Initial administrator setup refused to promote an existing account. Use a new email or assign the role explicitly after setup.");
            }

            var admin = new ApplicationUser { UserName = bootstrapEmail, Email = bootstrapEmail, EmailConfirmed = true, FullName = "Initial administrator", LockoutEnabled = true };
            var created = await users.CreateAsync(admin, bootstrapPassword);
            if (!created.Succeeded) throw new InvalidOperationException(string.Join(";", created.Errors.Select(x => x.Description)));
            var assigned = await users.AddToRoleAsync(admin, "Administrator");
            if (!assigned.Succeeded) throw new InvalidOperationException(string.Join(";", assigned.Errors.Select(x => x.Description)));
        }

        if (!services.GetRequiredService<IHostEnvironment>().IsDevelopment()) return;

        async Task<ApplicationUser> EnsureDemoUser(string email, string name, string role)
        {
            var user = await users.FindByEmailAsync(email);
            if (user is null)
            {
                user = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true, FullName = name, LockoutEnabled = true };
                var created = await users.CreateAsync(user, "DemoPass!2026");
                if (!created.Succeeded) throw new InvalidOperationException(string.Join(";", created.Errors.Select(x => x.Description)));
            }
            if (!await users.IsInRoleAsync(user, role))
            {
                var assigned = await users.AddToRoleAsync(user, role);
                if (!assigned.Succeeded) throw new InvalidOperationException(string.Join(";", assigned.Errors.Select(x => x.Description)));
            }
            return user;
        }

        var owner = await EnsureDemoUser("owner@foodraw.demo", "Ayesha Khan", "Restaurant Owner");
        var inspector = await EnsureDemoUser("inspector@foodraw.demo", "Demo Inspector", "Hygiene Inspector");
        await EnsureDemoUser("admin@foodraw.demo", "FoodRaw Administrator", "Administrator");
        await EnsureDemoUser("customer@foodraw.demo", "Demo Customer", "Customer");
        if (await db.Restaurants.AnyAsync()) return;

        var first = new Restaurant { Name = "Cedar & Spice", Address = "12 Food Street", District = "Gulberg", OwnerId = owner.Id };
        var second = new Restaurant { Name = "The Green Fork", Address = "4 Garden Avenue", District = "DHA", OwnerId = owner.Id };
        db.Restaurants.AddRange(first, second);
        await db.SaveChangesAsync();
        db.MenuItems.AddRange(
            new MenuItem { RestaurantId = first.Id, Name = "Smoky Chicken Bowl", Description = "Char-grilled chicken, rice and herbs.", Price = 12.50m },
            new MenuItem { RestaurantId = first.Id, Name = "Cedar Hummus Plate", Description = "Creamy hummus with warm flatbread.", Price = 7.25m },
            new MenuItem { RestaurantId = second.Id, Name = "Garden Pasta", Description = "Seasonal vegetables with basil pasta.", Price = 10m },
            new MenuItem { RestaurantId = second.Id, Name = "Citrus Salad", Description = "Fresh greens, citrus and toasted seeds.", Price = 6.50m });
        db.HygieneReports.AddRange(
            new HygieneReport { RestaurantId = first.Id, InspectorId = inspector.Id, Score = 94, Comments = "Fictional demonstration inspection: clean prep areas." },
            new HygieneReport { RestaurantId = second.Id, InspectorId = inspector.Id, Score = 89, Comments = "Fictional demonstration inspection: good storage practice." });
        await db.SaveChangesAsync();
    }
}
