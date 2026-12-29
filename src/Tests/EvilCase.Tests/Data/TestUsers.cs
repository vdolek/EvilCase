using EvilBrains.EvilCase.Data.DbContexts;
using EvilBrains.EvilCase.Data.Entities;
using EvilBrains.EvilCase.Domain.Users;

namespace EvilBrains.EvilCase.Tests.Data;

internal static class TestUsers
{
    /// <summary>
    /// A user in an account and a tenant of its own.
    /// </summary>
    public static async Task<User> Add(ApplicationDbContext context, string email, string passwordHash)
    {
        var account = new Account { Name = "users" };
        var tenant = new Tenant { AccountId = account.Id, Name = "users" };
        var user = new User
        {
            TenantId = tenant.Id,
            Email = email,
            Role = UserRole.Admin,
        };

        context.Accounts.Add(account);
        context.Tenants.Add(tenant);
        context.Users.Add(user);
        context.UserPasswords.Add(new() { UserId = user.Id, Hash = passwordHash });
        await context.SaveChangesAsync();

        // A later read must not be answered from the tracked row.
        context.ChangeTracker.Clear();

        return user;
    }
}
