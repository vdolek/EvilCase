using EvilBrains.EvilCase.Data.DbContexts;
using EvilBrains.EvilCase.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilCase.Auth;

internal sealed class KnownDeviceStore(IDbSession dbSession) : IKnownDeviceStore
{
    public async Task<Guid?> FindKnownDevice(string email, string tokenHash, DateTime now, CancellationToken token)
    {
        // The tenant filter is ignored: sign-in runs before a tenant is known.
        return await dbSession.Current.KnownDevices
            .IgnoreQueryFilters()
            .Where(device => device.TokenHash == tokenHash)
            .Where(device => device.Expires > now)
            .Where(device => device.User!.Email == email)
            .Select(static device => (Guid?)device.Id)
            .SingleOrDefaultAsync(token);
    }

    public async Task RenewKnownDevice(KnownDevice device, string? presentedTokenHash, int limit, DateTime now, CancellationToken token)
    {
        var context = dbSession.Current;

        await using var transaction = await dbSession.BeginTransaction(token);

        var kept = context.KnownDevices
            .Where(known => known.UserId == device.UserId)
            .OrderByDescending(static known => known.Created)
            .ThenByDescending(static known => known.Id)
            .Take(limit - 1);

        await context.KnownDevices
            .Where(known => known.UserId == device.UserId)
            .Where(known => known.Expires <= now || known.TokenHash == presentedTokenHash || !kept.Any(newer => newer.Id == known.Id))
            .ExecuteDeleteAsync(token);

        context.KnownDevices.Add(device);
        await context.SaveChangesAsync(token);

        await transaction.CommitAsync(token);
    }
}
