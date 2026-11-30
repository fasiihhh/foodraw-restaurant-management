using System.Data;
using FoodRaw.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FoodRaw.Services;

public sealed record RoleChangeResult(bool Succeeded, string Message);

public sealed class AdminRoleService(AppDbContext db, UserManager<ApplicationUser> users, RoleManager<IdentityRole> roles)
{
    private static readonly SemaphoreSlim MutationGate = new(1, 1);

    public async Task<RoleChangeResult> ChangeRoleAsync(string userId, string role, CancellationToken cancellationToken = default)
    {
        if (!await roles.RoleExistsAsync(role)) return new(false, "Unknown role.");
        var user = await users.FindByIdAsync(userId);
        if (user is null) return new(false, "User not found.");

        await MutationGate.WaitAsync(cancellationToken);
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            try
            {
                var current = await users.GetRolesAsync(user);
                if (role != "Administrator" && current.Contains("Administrator") && (await users.GetUsersInRoleAsync("Administrator")).Count <= 1)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return new(false, "The last administrator cannot be removed.");
                }

                var removed = await users.RemoveFromRolesAsync(user, current);
                if (!removed.Succeeded)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return new(false, "The existing role assignment could not be changed.");
                }
                var assigned = await users.AddToRoleAsync(user, role);
                if (!assigned.Succeeded)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return new(false, "The new role assignment could not be saved.");
                }
                await transaction.CommitAsync(cancellationToken);
                return new(true, "Role updated.");
            }
            catch (DbUpdateConcurrencyException)
            {
                await transaction.RollbackAsync(cancellationToken);
                return new(false, "The user changed concurrently. Refresh and try again.");
            }
            catch (InvalidOperationException)
            {
                await transaction.RollbackAsync(cancellationToken);
                return new(false, "The role change could not be completed.");
            }
        }
        finally
        {
            MutationGate.Release();
        }
    }
}
