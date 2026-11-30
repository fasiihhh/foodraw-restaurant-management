using System.ComponentModel.DataAnnotations;
namespace FoodRaw.Models;

public sealed class MenuItemInput { [Required, StringLength(100)] public string Name { get; set; } = ""; [Required, StringLength(300)] public string Description { get; set; } = ""; [Range(0.01, 100000)] public decimal Price { get; set; } public bool IsAvailable { get; set; } = true; }
public sealed class InspectionReportInput { [Range(1, int.MaxValue)] public int RestaurantId { get; set; } [Range(0, 100)] public int Score { get; set; } [Required, StringLength(500)] public string Comments { get; set; } = ""; }
public sealed class RestaurantInput { [Required, StringLength(80)] public string Name { get; set; } = ""; [Required, StringLength(160)] public string Address { get; set; } = ""; [Required, StringLength(60)] public string District { get; set; } = ""; public string? OwnerId { get; set; } }
