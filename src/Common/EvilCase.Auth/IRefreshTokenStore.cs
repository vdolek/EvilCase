using EvilBrains.EvilCase.Data.Entities;

namespace EvilBrains.EvilCase.Auth;

internal interface IRefreshTokenStore
{
    public Task AddRefreshToken(RefreshToken refreshToken, CancellationToken token);

    public Task<RefreshToken?> FindRefreshToken(string tokenHash, CancellationToken token);

    /// <summary>
    /// Holds the user's row to the end of the transaction. A rotation and a revocation of all sessions take it
    /// first, so neither runs inside the other.
    /// </summary>
    public Task LockUser(Guid userId, CancellationToken token);

    /// <summary>
    /// Spends the token and stores its replacement, both or neither. False where the token was already
    /// spent: the race is settled here.
    /// </summary>
    public Task<bool> RotateRefreshToken(Guid refreshTokenId, RefreshToken replacement, DateTime now, CancellationToken token);

    public Task RevokeSession(Guid authSessionId, DateTime now, CancellationToken token);

    /// <summary>
    /// Every session of the user, the kept one excepted.
    /// </summary>
    public Task RevokeAll(Guid userId, Guid? keptAuthSessionId, DateTime now, CancellationToken token);
}
