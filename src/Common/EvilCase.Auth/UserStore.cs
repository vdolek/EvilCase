using EvilBrains.EvilCase.Data.DbContexts;
using EvilBrains.EvilCase.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilCase.Auth;

// Every query here ignores the tenant filter: sign-in, refresh and the seed run before a tenant is known.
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

    public async Task<LoginAttempt> CountLoginAttempt(Guid userId, int maxAttempts, DateTime now, DateTime lockoutEnd, CancellationToken token)
    {
        // No tracking: the user read before the write is tracked and would hide the returned values.
        var updated = await dbSession.Current.Users
            .FromSql(
                $"""
                UPDATE "Users"
                SET "FailedLoginAttempts" = CASE WHEN "FailedLoginAttempts" + 1 >= {maxAttempts} THEN 0 ELSE "FailedLoginAttempts" + 1 END,
                    "LockoutEnd" = CASE WHEN "FailedLoginAttempts" + 1 >= {maxAttempts} THEN {lockoutEnd} ELSE "LockoutEnd" END
                WHERE "Id" = {userId} AND ("LockoutEnd" IS NULL OR "LockoutEnd" <= {now})
                RETURNING *
                """)
            .IgnoreQueryFilters()
            .AsNoTracking()
            .ToListAsync(token);

        return updated switch
        {
            [] => LoginAttempt.Refused,
            [{ FailedLoginAttempts: 0 }] => LoginAttempt.LockedOut,
            _ => LoginAttempt.Counted,
        };
    }

    public async Task RecordSuccessfulLogin(Guid userId, CancellationToken token)
    {
        await dbSession.Current.Users
            .IgnoreQueryFilters()
            .Where(user => user.Id == userId)
            .ExecuteUpdateAsync(
                static setters => setters
                    .SetProperty(static user => user.FailedLoginAttempts, 0)
                    .SetProperty(static user => user.LockoutEnd, (DateTime?)null),
                token);
    }

    public async Task<bool> Any(CancellationToken token)
    {
        return await dbSession.Current.Users.IgnoreQueryFilters().AnyAsync(token);
    }

    public async Task AddUser(User user, CancellationToken token)
    {
        dbSession.Current.Users.Add(user);

        await dbSession.Current.SaveChangesAsync(token);
    }
}
