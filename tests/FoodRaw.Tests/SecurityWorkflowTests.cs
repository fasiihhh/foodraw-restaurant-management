using FoodRaw.Data;
using FoodRaw.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FoodRaw.Tests;

public sealed class SecurityWorkflowTests
{
    [Fact]
    public async Task Simultaneous_checkouts_with_one_key_create_only_one_order()
    {
        await using var keeper = new SqliteConnection("Data Source=file:simultaneous?mode=memory&cache=shared");
        await keeper.OpenAsync();
        await using (var setup = NewDb(keeper))
        {
            await setup.Database.EnsureCreatedAsync();
            var user = new ApplicationUser { Id = "customer", UserName = "customer@test", FullName = "Customer" };
            var restaurant = new Restaurant { Name = "Concurrent", Address = "1", District = "D" };
            setup.Users.Add(user); setup.Restaurants.Add(restaurant); await setup.SaveChangesAsync();
            setup.MenuItems.Add(new MenuItem { RestaurantId = restaurant.Id, Name = "Meal", Description = "M", Price = 5 }); await setup.SaveChangesAsync();
        }

        await using var first = NewConnection(keeper); await using var second = NewConnection(keeper);
        await first.OpenAsync(); await second.OpenAsync();
        await using var firstDb = NewDb(first); await using var secondDb = NewDb(second);
        var itemId = await firstDb.MenuItems.Select(x => x.Id).SingleAsync();
        var firstResult = new CheckoutService(firstDb).PlaceAsync("customer", [new(itemId, 1)], "same-key");
        var secondResult = new CheckoutService(secondDb).PlaceAsync("customer", [new(itemId, 1)], "same-key");
        var results = await Task.WhenAll(firstResult, secondResult);
        Assert.All(results, result => Assert.True(result.Succeeded || result.Message.Contains("busy", StringComparison.OrdinalIgnoreCase)));
        await using var verify = NewDb(first); Assert.Equal(1, await verify.Orders.CountAsync());
    }

    [Fact]
    public async Task Authentication_succeeds_for_valid_credentials_and_fails_for_invalid_credentials()
    {
        await using var connection = NewConnection(); await connection.OpenAsync();
        await using var provider = await CreateIdentityProvider(connection);
        var users = provider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = new ApplicationUser { UserName = "auth@test", Email = "auth@test", FullName = "Auth", LockoutEnabled = true };
        Assert.True((await users.CreateAsync(user, "Password1!")).Succeeded);
        var signIn = provider.GetRequiredService<SignInManager<ApplicationUser>>();
        Assert.True((await signIn.CheckPasswordSignInAsync(user, "Password1!", true)).Succeeded);
        Assert.False((await signIn.CheckPasswordSignInAsync(user, "wrong", true)).Succeeded);
    }

    [Fact]
    public async Task Failed_role_assignment_preserves_original_role()
    {
        await using var connection = NewConnection(); await connection.OpenAsync();
        await using var provider = await CreateIdentityProvider(connection);
        var users = provider.GetRequiredService<UserManager<ApplicationUser>>();
        var roles = provider.GetRequiredService<RoleManager<IdentityRole>>();
        await roles.CreateAsync(new IdentityRole("Customer")); await roles.CreateAsync(new IdentityRole("Administrator"));
        var user = new ApplicationUser { UserName = "role@test", Email = "role@test", FullName = "Role" }; await users.CreateAsync(user, "Password1!"); await users.AddToRoleAsync(user, "Customer");
        var result = await provider.GetRequiredService<AdminRoleService>().ChangeRoleAsync(user.Id, "Missing Role");
        Assert.False(result.Succeeded); Assert.Contains("Customer", await users.GetRolesAsync(user));
    }

    [Fact]
    public async Task Last_administrator_cannot_be_removed_and_remains_administrator()
    {
        await using var connection = NewConnection(); await connection.OpenAsync();
        await using var provider = await CreateIdentityProvider(connection);
        var users = provider.GetRequiredService<UserManager<ApplicationUser>>(); var roles = provider.GetRequiredService<RoleManager<IdentityRole>>();
        await roles.CreateAsync(new IdentityRole("Customer")); await roles.CreateAsync(new IdentityRole("Administrator"));
        var admin = new ApplicationUser { UserName = "admin@test", Email = "admin@test", FullName = "Admin" }; await users.CreateAsync(admin, "Password1!"); await users.AddToRoleAsync(admin, "Administrator");
        var result = await provider.GetRequiredService<AdminRoleService>().ChangeRoleAsync(admin.Id, "Customer");
        Assert.False(result.Succeeded); Assert.Contains("Administrator", await users.GetRolesAsync(admin));
    }

    [Fact]
    public void Administrative_controller_requires_administrator_role()
    {
        var attribute = typeof(FoodRaw.Controllers.AdminController).GetCustomAttributes(typeof(Microsoft.AspNetCore.Authorization.AuthorizeAttribute), true).Cast<Microsoft.AspNetCore.Authorization.AuthorizeAttribute>().Single();
        Assert.Equal("Administrator", attribute.Roles);
    }

    private static AppDbContext NewDb(SqliteConnection connection) => new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options);
    private static SqliteConnection NewConnection(SqliteConnection? shared = null) => new(shared is null ? "Data Source=:memory:" : shared.ConnectionString);

    private static async Task<ServiceProvider> CreateIdentityProvider(SqliteConnection connection)
    {
        var services = new ServiceCollection();
        services.AddLogging(); services.AddDbContext<AppDbContext>(options => options.UseSqlite(connection));
        services.AddIdentity<ApplicationUser, IdentityRole>().AddEntityFrameworkStores<AppDbContext>();
        services.AddScoped<AdminRoleService>();
        var provider = services.BuildServiceProvider(); await provider.GetRequiredService<AppDbContext>().Database.EnsureCreatedAsync(); return provider;
    }
}
