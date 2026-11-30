using FoodRaw.Data;
using FoodRaw.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace FoodRaw.Tests;

public sealed class IntegrationTests : IAsyncLifetime
{
    private SqliteConnection _connection = null!;
    private AppDbContext _db = null!;
    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection("Data Source=:memory:"); await _connection.OpenAsync();
        _db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options); await _db.Database.EnsureCreatedAsync();
        var user = new ApplicationUser { Id = "customer", UserName = "customer@test", FullName = "Customer" }; _db.Users.Add(user);
        var a = new Restaurant { Name = "A", Address = "1", District = "D" }; var b = new Restaurant { Name = "B", Address = "2", District = "D" }; _db.Restaurants.AddRange(a, b); await _db.SaveChangesAsync();
        _db.MenuItems.AddRange(new MenuItem { RestaurantId = a.Id, Name = "Soup", Description = "S", Price = 2.50m }, new MenuItem { RestaurantId = b.Id, Name = "Rice", Description = "R", Price = 4.25m }); await _db.SaveChangesAsync();
    }
    public async Task DisposeAsync() { await _db.DisposeAsync(); await _connection.DisposeAsync(); }

    [Fact]
    public async Task Checkout_creates_one_order_per_restaurant_with_current_decimal_prices()
    { var items = await _db.MenuItems.ToListAsync(); var result = await new CheckoutService(_db).PlaceAsync("customer", new[] { new CartRequestLine(items[0].Id, 2), new CartRequestLine(items[1].Id, 1) }, "key-1"); var orders = await _db.Orders.Include(x => x.Items).ToListAsync(); Assert.True(result.Succeeded); Assert.Equal(2, orders.Count); Assert.Equal(9.25m, orders.Sum(x => x.Total)); Assert.Equal(2, orders[0].Items.Single().Quantity); }

    [Fact]
    public async Task Duplicate_checkout_key_does_not_create_duplicate_orders()
    { var item = await _db.MenuItems.FirstAsync(); var service = new CheckoutService(_db); await service.PlaceAsync("customer", new[] { new CartRequestLine(item.Id, 1) }, "same"); var second = await service.PlaceAsync("customer", new[] { new CartRequestLine(item.Id, 1) }, "same"); Assert.True(second.Succeeded); Assert.Single(await _db.Orders.ToListAsync()); }

    [Fact]
    public async Task Unavailable_items_and_invalid_quantities_are_rejected()
    { var item = await _db.MenuItems.FirstAsync(); item.IsAvailable = false; await _db.SaveChangesAsync(); var result = await new CheckoutService(_db).PlaceAsync("customer", new[] { new CartRequestLine(item.Id, 1) }, "bad"); Assert.False(result.Succeeded); Assert.Empty(await _db.Orders.ToListAsync()); var invalid = await new CheckoutService(_db).PlaceAsync("customer", new[] { new CartRequestLine(item.Id, 51) }, "bad2"); Assert.False(invalid.Succeeded); }

    [Fact]
    public async Task Conditional_status_update_protects_concurrent_writer()
    { var restaurant = await _db.Restaurants.FirstAsync(); var order = new Order { CustomerId = "customer", RestaurantId = restaurant.Id, CheckoutKey = "status", Total = 1, ConcurrencyToken = 0 }; _db.Orders.Add(order); await _db.SaveChangesAsync(); var changed = await _db.Orders.Where(x => x.Id == order.Id && x.Status == OrderStatuses.Pending && x.ConcurrencyToken == 0).ExecuteUpdateAsync(x => x.SetProperty(o => o.Status, OrderStatuses.Accepted).SetProperty(o => o.ConcurrencyToken, o => o.ConcurrencyToken + 1)); var stale = await _db.Orders.Where(x => x.Id == order.Id && x.Status == OrderStatuses.Pending && x.ConcurrencyToken == 0).ExecuteUpdateAsync(x => x.SetProperty(o => o.Status, OrderStatuses.Rejected)); Assert.Equal(1, changed); Assert.Equal(0, stale); Assert.Equal(OrderStatuses.Accepted, await _db.Orders.Where(x => x.Id == order.Id).Select(x => x.Status).SingleAsync()); }

    [Fact]
    public async Task Order_persists_when_menu_price_changes_after_checkout()
    { var item = await _db.MenuItems.FirstAsync(); var result = await new CheckoutService(_db).PlaceAsync("customer", new[] { new CartRequestLine(item.Id, 2) }, "history"); item.Price = 99; await _db.SaveChangesAsync(); var line = await _db.OrderItems.SingleAsync(); Assert.True(result.Succeeded); Assert.Equal(2.50m, line.UnitPrice); }

    [Fact] public async Task Hygiene_score_attribute_is_bounded() { var attribute = (System.ComponentModel.DataAnnotations.RangeAttribute)typeof(HygieneReport).GetProperty(nameof(HygieneReport.Score))!.GetCustomAttributes(typeof(System.ComponentModel.DataAnnotations.RangeAttribute), false).Single(); Assert.Equal(0, attribute.Minimum); Assert.Equal(100, attribute.Maximum); }
}
