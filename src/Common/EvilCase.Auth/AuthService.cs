using EvilBrains.EvilCase.Data.DbContexts;
using EvilBrains.EvilCase.Data.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EvilBrains.EvilCase.Auth;

internal sealed class AuthService(
    IDbSession dbSession,
    IUserStore userStore,
    IRefreshTokenStore refreshTokenStore,
    IKnownDeviceStore knownDeviceStore,
    ILoginLockout loginLockout,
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

    private static readonly TimeSpan KnownDeviceExpiration = TimeSpan.FromDays(365);

    private const int MaxKnownDevices = 10;

    /// <summary>
    /// A hash of the configured hasher, verified for an unknown e-mail.
    /// </summary>
    private static string? decoyHash;

    public async Task<LoginResult> Login(string email, string password, ClientInfo client, CancellationToken token)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var normalized = EmailNormalizer.Normalize(email);
        var user = await userStore.FindByEmail(normalized, token);
        var presentedDeviceHash = client.KnownDevice is { } presented ? RefreshTokenValue.Hash(presented) : null;

        // A known device skips the e-mail's ceiling, so nobody else can lock the user out with it. Its client's
        // lockout holds, and one of the device itself from every address, should the cookie leak.
        var knownDeviceId = presentedDeviceHash is null
            ? null
            : await knownDeviceStore.FindKnownDevice(normalized, presentedDeviceHash, now, token);

        // An unknown e-mail is counted and locked like a known one, so no answer tells them apart.
        var attempt = await loginLockout.CountLoginAttempt(normalized, client.Partition, knownDeviceId, token);

        if (attempt is null)
            return LoginFailure.LockedOut;

        // Read for an unknown e-mail too, and the decoy verified in place of a missing hash: response time must not
        // sort known e-mails from unknown ones.
        var passwordHash = await userStore.FindPasswordHash(user?.Id ?? Guid.Empty, token);

        if (passwordHash is null)
        {
            decoyHash ??= passwordHasher.HashPassword(null!, "");
            passwordHasher.VerifyHashedPassword(null!, decoyHash, password);
        }

        var verification = user is null || passwordHash is null
            ? PasswordVerificationResult.Failed
            : passwordHasher.VerifyHashedPassword(user, passwordHash, password);

        if (user is null || passwordHash is null || verification == PasswordVerificationResult.Failed)
            return await loginLockout.IsLockedOut(attempt, token) ? LoginFailure.LockedOut : LoginFailure.InvalidCredentials;

        await loginLockout.ForgetLoginAttempt(attempt, token);

        if (verification == PasswordVerificationResult.SuccessRehashNeeded)
            await userStore.RehashPassword(user.Id, passwordHash, passwordHasher.HashPassword(user, password), token);

        var sessionExpires = now.Add(options.Value.RefreshToken.SessionExpiration);
        var (stored, session) = this.NewSession(user, Guid.NewGuid(), sessionExpires, client, now);

        await refreshTokenStore.AddRefreshToken(stored, token);

        var device = RefreshTokenValue.Create();
        var deviceExpires = now.Add(KnownDeviceExpiration);

        await knownDeviceStore.RenewKnownDevice(
            new() { UserId = user.Id, TokenHash = RefreshTokenValue.Hash(device), Expires = deviceExpires },
            presentedDeviceHash,
            MaxKnownDevices,
            now,
            token);

        logger.LogInformation("User {UserId} signed in", user.Id);

        return session with { KnownDevice = device, KnownDeviceExpires = deviceExpires };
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
        await using var transaction = await dbSession.BeginTransaction(token);

        await refreshTokenStore.LockUser(userId, token);
        await refreshTokenStore.RevokeAll(userId, keptAuthSessionId: null, timeProvider.GetUtcNow().UtcDateTime, token);

        await transaction.CommitAsync(token);
    }

    public async Task<PasswordChangeOutcome> ChangePassword(
        Guid userId,
        string currentPassword,
        string newPassword,
        Guid? keptAuthSessionId,
        CancellationToken token)
    {
        // Both writes or neither: a new password never leaves the old sessions live.
        await using var transaction = await dbSession.BeginTransaction(token);

        await refreshTokenStore.LockUser(userId, token);

        var user = await userStore.FindById(userId, token)
            ?? throw new InvalidOperationException("The signed-in user does not exist");

        var passwordHash = await userStore.FindPasswordHash(userId, token)
            ?? throw new InvalidOperationException("The signed-in user has no password");

        if (passwordHasher.VerifyHashedPassword(user, passwordHash, currentPassword) == PasswordVerificationResult.Failed)
            return PasswordChangeOutcome.WrongPassword;

        await userStore.SetPasswordHash(userId, passwordHasher.HashPassword(user, newPassword), token);
        await refreshTokenStore.RevokeAll(userId, keptAuthSessionId, timeProvider.GetUtcNow().UtcDateTime, token);

        await transaction.CommitAsync(token);

        return PasswordChangeOutcome.Changed;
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
