using EvilBrains.EvilCase.Data.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EvilBrains.EvilCase.Auth;

internal sealed class AuthService(
    IUserStore userStore,
    IRefreshTokenStore refreshTokenStore,
    IAuthTokenService authTokenService,
    IPasswordHasher<User> passwordHasher,
    IOptions<AuthSettings> options,
    TimeProvider timeProvider,
    ILogger<AuthService> logger) : IAuthService
{
    /// <summary>
    /// Within this window a revoked token is a two-tab race, not a replay: the cookie already holds the
    /// replacement.
    /// </summary>
    private static readonly TimeSpan ReplayGracePeriod = TimeSpan.FromSeconds(30);

    /// <summary>
    /// A hash of the configured hasher, verified for an unknown e-mail.
    /// </summary>
    private static string? decoyHash;

    public async Task<LoginResult> Login(string email, string password, ClientInfo client, CancellationToken token)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var user = await userStore.FindByEmail(email, token);

        if (user is null)
        {
            // The same work a real verification costs, so response time does not sort known e-mails
            // from unknown ones.
            decoyHash ??= passwordHasher.HashPassword(null!, "");
            passwordHasher.VerifyHashedPassword(null!, decoyHash, password);
            return LoginFailure.InvalidCredentials;
        }

        var lockout = options.Value.Lockout;

        var attempt = await userStore.CountLoginAttempt(user.Id, lockout.MaxFailedAttempts, now, now.Add(lockout.Duration), token);

        if (attempt == LoginAttempt.Refused)
            return LoginFailure.LockedOut;

        // SuccessRehashNeeded is a success; nothing rehashes.
        if (passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password) == PasswordVerificationResult.Failed)
        {
            if (attempt != LoginAttempt.LockedOut)
                return LoginFailure.InvalidCredentials;

            logger.LogWarning("User {UserId} was locked out after {Attempts} failed sign-in attempts", user.Id, lockout.MaxFailedAttempts);

            return LoginFailure.LockedOut;
        }

        await userStore.RecordSuccessfulLogin(user.Id, token);

        var sessionExpires = now.Add(options.Value.RefreshToken.SessionExpiration);
        var (stored, session) = this.NewSession(user, Guid.NewGuid(), sessionExpires, client, now);

        await refreshTokenStore.AddRefreshToken(stored, token);

        logger.LogInformation("User {UserId} signed in", user.Id);

        return session;
    }

    public async Task<RefreshResult> Refresh(string refreshToken, ClientInfo client, CancellationToken token)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var stored = await refreshTokenStore.FindRefreshToken(RefreshTokenValue.Hash(refreshToken), token);

        if (stored is null)
            return RefreshFailure.Rejected;

        if (stored.RevokedAt is { } revokedAt)
            return await this.HandleReplay(stored, revokedAt, now, token);

        if (stored.Expires <= now || stored.SessionExpires <= now)
            return RefreshFailure.Rejected;

        var user = await userStore.FindById(stored.UserId, token);
        if (user is null)
            return RefreshFailure.Rejected;

        var (replacement, session) = this.NewSession(user, stored.AuthSessionId, stored.SessionExpires, client, now);

        // The rotation settles the race, not the read above: only the caller whose update finds
        // the row unrevoked may spend it.
        if (!await refreshTokenStore.RotateRefreshToken(stored.Id, replacement, now, token))
            return RefreshFailure.Raced;

        return session;
    }

    public async Task SignOut(string refreshToken, CancellationToken token)
    {
        var stored = await refreshTokenStore.FindRefreshToken(RefreshTokenValue.Hash(refreshToken), token);

        if (stored is not null)
            await refreshTokenStore.RevokeSession(stored.AuthSessionId, timeProvider.GetUtcNow().UtcDateTime, token);
    }

    public async Task SignOutEverywhere(Guid userId, CancellationToken token)
    {
        await refreshTokenStore.RevokeAll(userId, timeProvider.GetUtcNow().UtcDateTime, token);

        logger.LogInformation("Every session of user {UserId} was revoked", userId);
    }

    private async Task<RefreshResult> HandleReplay(RefreshToken stored, DateTime revokedAt, DateTime now, CancellationToken token)
    {
        if (now - revokedAt <= ReplayGracePeriod)
            return RefreshFailure.Raced;

        logger.LogWarning(
            "A refresh token of session {AuthSessionId} was replayed {Age} after it was revoked; the session is being ended",
            stored.AuthSessionId,
            now - revokedAt);

        await refreshTokenStore.RevokeSession(stored.AuthSessionId, now, token);

        return RefreshFailure.Rejected;
    }

    /// <summary>
    /// Writes nothing: the caller stores the token, and the session is valid only once it has.
    /// </summary>
    private (RefreshToken Stored, AuthSession Session) NewSession(
        User user,
        Guid authSessionId,
        DateTime sessionExpires,
        ClientInfo client,
        DateTime now)
    {
        var value = RefreshTokenValue.Create();
        var expires = now.Add(options.Value.RefreshToken.Expiration);

        if (expires > sessionExpires)
            expires = sessionExpires;

        var stored = new RefreshToken
        {
            UserId = user.Id,
            AuthSessionId = authSessionId,
            TokenHash = RefreshTokenValue.Hash(value),
            Expires = expires,
            SessionExpires = sessionExpires,
            CreatedByIp = client.IpAddress,
            UserAgent = client.UserAgent,
        };

        var accessToken = authTokenService.Generate(user, authSessionId);

        var session = new AuthSession
        {
            AccessToken = accessToken.Value,
            AccessTokenExpires = accessToken.ExpiresAt,
            RefreshToken = value,
            RefreshTokenExpires = expires,
            Email = user.Email,
            Role = user.Role,
        };

        return (stored, session);
    }
}
