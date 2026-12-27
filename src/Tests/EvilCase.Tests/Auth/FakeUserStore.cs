using EvilBrains.EvilCase.Auth;
using EvilBrains.EvilCase.Data.Entities;

namespace EvilBrains.EvilCase.Tests.Auth;

internal sealed class FakeUserStore : IUserStore
{
    private readonly List<User> users = [];

    public User SeedUser(User user)
    {
        this.users.Add(user);

        return user;
    }

    public User GetUser(Guid userId)
    {
        return this.users.Single(user => user.Id == userId);
    }

    public async Task<User?> FindByEmail(string email, CancellationToken token)
    {
        var normalized = EmailNormalizer.Normalize(email);

        return this.users.Find(user => string.Equals(user.Email, normalized, StringComparison.Ordinal));
    }

    public async Task<User?> FindById(Guid userId, CancellationToken token)
    {
        return this.users.Find(user => user.Id == userId);
    }

    public async Task<bool> Any(CancellationToken token)
    {
        return this.users.Count > 0;
    }

    public async Task AddUser(User user, CancellationToken token)
    {
        this.users.Add(user);
    }

    public async Task RehashPassword(Guid userId, string currentHash, string newHash, CancellationToken token)
    {
        var index = this.users.FindIndex(user => user.Id == userId && string.Equals(user.PasswordHash, currentHash, StringComparison.Ordinal));

        if (index >= 0)
            this.users[index] = this.users[index] with { PasswordHash = newHash };
    }

    public async Task SetPasswordHash(Guid userId, string passwordHash, CancellationToken token)
    {
        var index = this.users.FindIndex(user => user.Id == userId);

        this.users[index] = this.users[index] with { PasswordHash = passwordHash };
    }
}
