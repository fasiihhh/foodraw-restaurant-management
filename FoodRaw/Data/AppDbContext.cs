using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace FoodRaw.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Restaurant> Restaurants => Set<Restaurant>();
    public DbSet<MenuItem> MenuItems => Set<MenuItem>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<HygieneReport> HygieneReports => Set<HygieneReport>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<Restaurant>().HasIndex(x => x.Name).IsUnique();
        modelBuilder.Entity<MenuItem>().HasIndex(x => new { x.RestaurantId, x.Name }).IsUnique();
        modelBuilder.Entity<Order>().Property(x => x.Total).HasPrecision(18, 2);
        modelBuilder.Entity<OrderItem>().Property(x => x.UnitPrice).HasPrecision(18, 2);
        modelBuilder.Entity<Order>().Property(x => x.CheckoutKey).HasDefaultValue("");
        modelBuilder.Entity<Order>().Property(x => x.ConcurrencyToken).IsConcurrencyToken().ValueGeneratedNever();
        modelBuilder.Entity<Order>().HasIndex(x => new { x.CustomerId, x.CheckoutKey, x.RestaurantId }).IsUnique();
        modelBuilder.Entity<Restaurant>().HasOne(x => x.Owner).WithMany(x => x.Restaurants).HasForeignKey(x => x.OwnerId).OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<Order>().HasOne(x => x.Customer).WithMany(x => x.Orders).HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<HygieneReport>().HasOne(x => x.Inspector).WithMany(x => x.HygieneReports).HasForeignKey(x => x.InspectorId).OnDelete(DeleteBehavior.Restrict);
    }
}
