using EvilBrains.EvilCase.Auth;
using EvilBrains.EvilCase.Data.Entities;

namespace EvilBrains.EvilCase.Tests.Auth;

internal sealed class FakeUserStore : IUserStore
{
    private readonly List<User> users = [];

    private readonly Dictionary<Guid, string> passwordHashes = [];

    public User SeedUser(User user, string passwordHash)
    {
        this.users.Add(user);
        this.passwordHashes[user.Id] = passwordHash;

        return user;
    }

    public string GetPasswordHash(Guid userId)
    {
        return this.passwordHashes[userId];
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

    public async Task AddUser(User user, string passwordHash, CancellationToken token)
    {
        this.SeedUser(user, passwordHash);
    }

    public async Task<string?> FindPasswordHash(Guid userId, CancellationToken token)
    {
        return this.passwordHashes.GetValueOrDefault(userId);
    }

    public async Task RehashPassword(Guid userId, string currentHash, string newHash, CancellationToken token)
    {
        if (this.passwordHashes.TryGetValue(userId, out var stored) && string.Equals(stored, currentHash, StringComparison.Ordinal))
            this.passwordHashes[userId] = newHash;
    }

    public async Task SetPasswordHash(Guid userId, string passwordHash, CancellationToken token)
    {
        this.passwordHashes[userId] = passwordHash;
    }
}
