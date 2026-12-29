using EvilBrains.EvilCase.Auth;
using EvilBrains.EvilCase.Data.DbContexts;
using EvilBrains.EvilCase.Data.Entities;
using EvilBrains.EvilCase.Tests.Data;

namespace EvilBrains.EvilCase.Tests.Auth;

public class UserStoreTests
{
    [Test]
    public async Task FindByEmailFindsTheUserWithNoTenantInContext()
    {
        var userContext = new StubUserContext();
        await using var context = TestDatabase.CreateMigrated(userContext);
        var store = new UserStore(new FixedDbSession(context));
        var user = await SeedUser(context);

        var found = await store.FindByEmail(user.Email, CancellationToken.None);

        Assert.That(found?.Id, Is.EqualTo(user.Id), "sign-in must find the user before a tenant is known");
    }

    [Test]
    public async Task FindByIdFindsTheUserWithNoTenantInContext()
    {
        var userContext = new StubUserContext();
        await using var context = TestDatabase.CreateMigrated(userContext);
        var store = new UserStore(new FixedDbSession(context));
        var user = await SeedUser(context);

        var found = await store.FindById(user.Id, CancellationToken.None);

        Assert.That(found?.Id, Is.EqualTo(user.Id), "token refresh must find the user before a tenant is known");
    }

    [Test]
    public async Task RehashPasswordWritesWithNoTenantInContextAndNotOverAChangedPassword()
    {
        var userContext = new StubUserContext();
        await using var context = TestDatabase.CreateMigrated(userContext);
        var store = new UserStore(new FixedDbSession(context));
        var user = await SeedUser(context);

        await store.RehashPassword(user.Id, "unused", "rehashed", CancellationToken.None);
        await store.RehashPassword(user.Id, "unused", "stale", CancellationToken.None);

        var stored = await store.FindPasswordHash(user.Id, CancellationToken.None);

        Assert.That(stored, Is.EqualTo("rehashed"), "a password changed meanwhile must not be overwritten");
    }

    private static async Task<User> SeedUser(ApplicationDbContext context)
    {
        return await TestUsers.Add(context, $"{Guid.CreateVersion7()}@evilcase.test", "unused");
    }
}
