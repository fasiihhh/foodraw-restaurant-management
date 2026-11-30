using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace FoodRaw.Data;

public class ApplicationUser : IdentityUser
{
    [Required, MaxLength(120)] public string FullName { get; set; } = "";
    public ICollection<Restaurant> Restaurants { get; set; } = [];
    public ICollection<Order> Orders { get; set; } = [];
    public ICollection<HygieneReport> HygieneReports { get; set; } = [];
}

public class Restaurant
{
    public int Id { get; set; }
    [Required, MaxLength(80)] public string Name { get; set; } = "";
    [Required, MaxLength(160)] public string Address { get; set; } = "";
    [Required, MaxLength(60)] public string District { get; set; } = "";
    public string? OwnerId { get; set; }
    public ApplicationUser? Owner { get; set; }
    public ICollection<MenuItem> MenuItems { get; set; } = [];
    public ICollection<Order> Orders { get; set; } = [];
    public ICollection<HygieneReport> HygieneReports { get; set; } = [];
}

public class MenuItem
{
    public int Id { get; set; }
    [Required, MaxLength(100)] public string Name { get; set; } = "";
    [Required, MaxLength(300)] public string Description { get; set; } = "";
    [Range(0.01, 100000)] public decimal Price { get; set; }
    public bool IsAvailable { get; set; } = true;
    public int RestaurantId { get; set; }
    public Restaurant Restaurant { get; set; } = null!;
}

public class Order
{
    public int Id { get; set; }
    public string CustomerId { get; set; } = "";
    public ApplicationUser Customer { get; set; } = null!;
    public int RestaurantId { get; set; }
    public Restaurant Restaurant { get; set; } = null!;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    [Required, MaxLength(20)] public string Status { get; set; } = OrderStatuses.Pending;
    public decimal Total { get; set; }
    [Required, MaxLength(64)] public string CheckoutKey { get; set; } = "";
    public long ConcurrencyToken { get; set; }
    public ICollection<OrderItem> Items { get; set; } = [];
}

public class OrderItem
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public Order Order { get; set; } = null!;
    public int MenuItemId { get; set; }
    public MenuItem MenuItem { get; set; } = null!;
    [Range(1, 50)] public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}

public class HygieneReport
{
    public int Id { get; set; }
    public int RestaurantId { get; set; }
    public Restaurant Restaurant { get; set; } = null!;
    public string InspectorId { get; set; } = "";
    public ApplicationUser Inspector { get; set; } = null!;
    [Range(0, 100)] public int Score { get; set; }
    [Required, MaxLength(500)] public string Comments { get; set; } = "";
    public DateTime InspectionDate { get; set; } = DateTime.UtcNow;
}

public static class OrderStatuses
{
    public const string Pending = "Pending";
    public const string Accepted = "Accepted";
    public const string Rejected = "Rejected";
    public const string Completed = "Completed";

    public static bool CanMove(string current, string next) => (current, next) switch
    {
        (Pending, Accepted) or (Pending, Rejected) or (Accepted, Completed) => true,
        _ => false
    };

    public static bool IsKnown(string status) => status is Pending or Accepted or Rejected or Completed;
}
