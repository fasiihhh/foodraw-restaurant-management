using FoodRaw.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace FoodRaw.Services;

public sealed record CheckoutResult(bool Succeeded, string Message, int OrderCount = 0);

public sealed class CheckoutService(AppDbContext db)
{
    public async Task<CheckoutResult> PlaceAsync(string customerId, IReadOnlyCollection<CartRequestLine> lines, string checkoutKey, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(checkoutKey)) return new(false, "Checkout could not be started. Please refresh and try again.");
        if (lines.Count == 0) return new(false, "Your cart is empty.");
        if (lines.Any(x => x.MenuItemId <= 0 || x.Quantity is < 1 or > 50)) return new(false, "Cart quantities must be between 1 and 50.");

        await using IDbContextTransaction? transaction = await BeginTransactionSafelyAsync(cancellationToken);
        if (transaction is null) return new(false, "Checkout could not be started. Please try again.");
        try
        {
            var existing = await db.Orders.CountAsync(x => x.CustomerId == customerId && x.CheckoutKey == checkoutKey, cancellationToken);
            if (existing > 0) { await transaction.CommitAsync(cancellationToken); return new(true, "This checkout was already processed.", existing); }
            var ids = lines.Select(x => x.MenuItemId).Distinct().ToArray();
            var menu = await db.MenuItems.Where(x => ids.Contains(x.Id)).ToDictionaryAsync(x => x.Id, cancellationToken);
            if (menu.Count != ids.Length || menu.Values.Any(x => !x.IsAvailable)) return new(false, "One or more items are no longer available.");
            var orders = new List<Order>();
            foreach (var group in lines.GroupBy(x => menu[x.MenuItemId].RestaurantId))
            {
                var order = new Order { CustomerId = customerId, RestaurantId = group.Key, CheckoutKey = checkoutKey, ConcurrencyToken = 0 };
                foreach (var line in group)
                {
                    var item = menu[line.MenuItemId];
                    order.Items.Add(new OrderItem { MenuItemId = item.Id, Quantity = line.Quantity, UnitPrice = item.Price });
                    order.Total += item.Price * line.Quantity;
                }
                orders.Add(order);
            }
            db.Orders.AddRange(orders); await db.SaveChangesAsync(cancellationToken); await transaction.CommitAsync(cancellationToken);
            return new(true, $"Checkout successful: {orders.Count} order(s) created.", orders.Count);
        }
        catch (DbUpdateConcurrencyException)
        {
            await RollbackSafelyAsync(transaction, cancellationToken);
            return new(false, "Checkout conflicted with another update. Please review your cart and try again.");
        }
        catch (DbUpdateException)
        {
            await RollbackSafelyAsync(transaction, cancellationToken);
            return await AlreadyProcessedOrFailedAsync(customerId, checkoutKey, cancellationToken);
        }
        catch (SqliteException)
        {
            await RollbackSafelyAsync(transaction, cancellationToken);
            return new(false, "Checkout could not be completed because the database was busy. Please try again.");
        }
        catch (InvalidOperationException)
        {
            await RollbackSafelyAsync(transaction, cancellationToken);
            return new(false, "Checkout could not be completed. Please try again.");
        }
    }

    private async Task<IDbContextTransaction?> BeginTransactionSafelyAsync(CancellationToken cancellationToken)
    {
        try { return await db.Database.BeginTransactionAsync(cancellationToken); }
        catch (SqliteException) { return null; }
        catch (InvalidOperationException) { return null; }
    }

    private async Task<CheckoutResult> AlreadyProcessedOrFailedAsync(string customerId, string checkoutKey, CancellationToken cancellationToken)
    {
        try
        {
            var existing = await db.Orders.CountAsync(x => x.CustomerId == customerId && x.CheckoutKey == checkoutKey, cancellationToken);
            return existing > 0 ? new(true, "This checkout was already processed.", existing) : new(false, "Checkout could not be completed. Please try again.");
        }
        catch (SqliteException) { return new(false, "Checkout could not be completed because the database was busy. Please try again."); }
    }

    private static async Task RollbackSafelyAsync(IDbContextTransaction transaction, CancellationToken cancellationToken)
    {
        try { await transaction.RollbackAsync(cancellationToken); }
        catch (InvalidOperationException) { }
        catch (SqliteException) { }
    }
}

public sealed record CartRequestLine(int MenuItemId, int Quantity);
