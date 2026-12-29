using EvilBrains.EvilCase.Data.DbContexts;
using EvilBrains.EvilCase.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilCase.Auth;

// Every read here ignores the tenant filter: sign-in, refresh and the seed run before a tenant is known.
internal sealed class UserStore(IDbSession dbSession) : IUserStore
{
    public async Task<User?> FindByEmail(string email, CancellationToken token)
    {
        var normalized = EmailNormalizer.Normalize(email);

        return await dbSession.Current.Users
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(user => user.Email == normalized, token);
    }

    public async Task<User?> FindById(Guid userId, CancellationToken token)
    {
        return await dbSession.Current.Users
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(user => user.Id == userId, token);
    }

    public async Task<bool> Any(CancellationToken token)
    {
        return await dbSession.Current.Users.IgnoreQueryFilters().AnyAsync(token);
    }

    public async Task AddUser(User user, string passwordHash, CancellationToken token)
    {
        dbSession.Current.Users.Add(user);
        dbSession.Current.UserPasswords.Add(new() { UserId = user.Id, Hash = passwordHash });

        await dbSession.Current.SaveChangesAsync(token);
    }

    public async Task<string?> FindPasswordHash(Guid userId, CancellationToken token)
    {
        return await dbSession.Current.UserPasswords
            .Where(password => password.UserId == userId)
            .Select(static password => password.Hash)
            .SingleOrDefaultAsync(token);
    }

    public async Task RehashPassword(Guid userId, string currentHash, string newHash, CancellationToken token)
    {
        await dbSession.Current.UserPasswords
            .Where(password => password.UserId == userId)
            .Where(password => password.Hash == currentHash)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(static password => password.Hash, newHash),
                token);
    }

    public async Task SetPasswordHash(Guid userId, string passwordHash, CancellationToken token)
    {
        // The subquery keeps the tenant filter of "Users".
        await dbSession.Current.UserPasswords
            .Where(password => password.UserId == userId)
            .Where(password => dbSession.Current.Users.Any(user => user.Id == password.UserId))
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(static password => password.Hash, passwordHash),
                token);
    }
}
