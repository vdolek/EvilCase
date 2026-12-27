using EvilBrains.EvilCase.Data.DbContexts;
using EvilBrains.EvilCase.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilCase.Auth;

internal sealed class RefreshTokenStore(IDbSession dbSession) : IRefreshTokenStore
{
    public async Task AddRefreshToken(RefreshToken refreshToken, CancellationToken token)
    {
        dbSession.Current.RefreshTokens.Add(refreshToken);
        await dbSession.Current.SaveChangesAsync(token);
    }

    public async Task<RefreshToken?> FindRefreshToken(string tokenHash, CancellationToken token)
    {
        return await dbSession.Current.RefreshTokens.SingleOrDefaultAsync(token => token.TokenHash == tokenHash, token);
    }

    public async Task LockUser(Guid userId, CancellationToken token)
    {
        // Not FOR UPDATE, which would also hold up every insert of a row referencing the user.
        await dbSession.Current.Users
            .FromSql($"""SELECT * FROM "Users" WHERE "Id" = {userId} FOR NO KEY UPDATE""")
            .IgnoreQueryFilters()
            .Select(static user => user.Id)
            .SingleAsync(token);
    }

    // The RevokedAt filter settles two callers of one token: the second re-evaluates it after the first commits and
    // changes no row. The user's lock keeps a replacement from slipping past a revocation of all sessions.
    public async Task<bool> RotateRefreshToken(Guid refreshTokenId, RefreshToken replacement, DateTime now, CancellationToken token)
    {
        var context = dbSession.Current;

        await using var transaction = await dbSession.BeginTransaction(token);

        await this.LockUser(replacement.UserId, token);

        var spent = await context.RefreshTokens
            .Where(token => token.Id == refreshTokenId)
            .Where(static token => token.RevokedAt == null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(static token => token.RevokedAt, now)
                    .SetProperty(static token => token.LastUsed, now),
                token);

        if (spent == 0)
            return false;

        context.RefreshTokens.Add(replacement);
        await context.SaveChangesAsync(token);

        await transaction.CommitAsync(token);

        return true;
    }

    public async Task RevokeSession(Guid authSessionId, DateTime now, CancellationToken token)
    {
        await dbSession.Current.RefreshTokens
            .Where(token => token.AuthSessionId == authSessionId)
            .Where(static token => token.RevokedAt == null)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(static token => token.RevokedAt, now),
                token);
    }

    public async Task RevokeAll(Guid userId, Guid? keptAuthSessionId, DateTime now, CancellationToken token)
    {
        var tokens = dbSession.Current.RefreshTokens.Where(token => token.UserId == userId);

        if (keptAuthSessionId is { } kept)
            tokens = tokens.Where(token => token.AuthSessionId != kept);

        await tokens
            .Where(static token => token.RevokedAt == null)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(static token => token.RevokedAt, now),
                token);
    }
}
