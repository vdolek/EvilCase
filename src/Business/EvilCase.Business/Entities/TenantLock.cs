using EvilBrains.EvilCase.Data.DbContexts;
using EvilBrains.EvilCase.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilCase.Business.Entities;

internal static class TenantLock
{
    /// <summary>
    /// Holds up every other holder in the tenant until the running transaction ends, so what it checks stays true.
    /// </summary>
    public static async Task LockTenant(this IDbSession dbSession, IUserContext userContext, CancellationToken token)
    {
        await dbSession.Current.Tenants
            .FromSql($"""SELECT * FROM "Tenants" WHERE "Id" = {userContext.TenantId} FOR NO KEY UPDATE""")
            .Select(static tenant => tenant.Id)
            .SingleAsync(token);
    }
}
