using EvilBrains.EvilCase.Data.Entities;

namespace EvilBrains.EvilCase.Auth;

internal interface IUserStore
{
    public Task<User?> FindByEmail(string email, CancellationToken token);

    public Task<User?> FindById(Guid userId, CancellationToken token);

    public Task<bool> Any(CancellationToken token);

    public Task AddUser(User user, string passwordHash, CancellationToken token);

    public Task<string?> FindPasswordHash(Guid userId, CancellationToken token);

    /// <summary>
    /// For the signed-in tenant's user only.
    /// </summary>
    public Task SetPasswordHash(Guid userId, string passwordHash, CancellationToken token);

    /// <summary>
    /// At sign-in, before a tenant is known. Writes nothing when the password changed meanwhile.
    /// </summary>
    public Task RehashPassword(Guid userId, string currentHash, string newHash, CancellationToken token);
}
