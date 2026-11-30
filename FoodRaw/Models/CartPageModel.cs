using FoodRaw.Controllers;

namespace FoodRaw.Models;

public sealed class CartPageModel
{
    public IReadOnlyList<CartLine> Lines { get; init; } = [];
    public string CheckoutKey { get; init; } = "";
    public decimal Total => Lines.Sum(x => x.Price * x.Quantity);
}
