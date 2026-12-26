using System.Security.Cryptography;
using System.Text;
using EvilBrains.EvilCase.Data.DbContexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EvilBrains.EvilCase.Auth;

// Every write is one statement committed on its own: a decision rests on the stored row, never on a read before it.
internal sealed class LoginLockout(
    IDbSession dbSession,
    IOptions<AuthSettings> options,
    TimeProvider timeProvider,
    ILogger<LoginLockout> logger) : ILoginLockout
{
    /// <summary>
    /// Prefixes the partition that counts a known device's failures from every address.
    /// </summary>
    private const string DevicePrefix = "device:";

    /// <summary>
    /// The partition that counts an e-mail's failures from every client; no client partition looks like it.
    /// </summary>
    private const string EveryClient = "*";

    public async Task<LoginAttempt?> CountLoginAttempt(string email, string clientPartition, Guid? knownDeviceId, CancellationToken token)
    {
        // PostgreSQL keeps microseconds; a success finds this attempt's rows by their exact time.
        var now = timeProvider.GetUtcNow().UtcDateTime;
        now = now.AddTicks(-(now.Ticks % TimeSpan.TicksPerMicrosecond));

        var attempt = new LoginAttempt
        {
            EmailHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(email))),
            Partitions = knownDeviceId is { } deviceId ? [clientPartition, DevicePrefix + deviceId.ToString("N", CultureInfo.InvariantCulture)] : [clientPartition],
            EveryClient = knownDeviceId is null,
            Time = now,
        };

        var lockout = options.Value.Lockout;
        var failures = dbSession.Current.LoginFailures;

        // Failures older than their lockout are forgotten: they would have expired as one by now.
        var forgetBefore = now.Subtract(lockout.Duration > lockout.EmailDuration ? lockout.Duration : lockout.EmailDuration);

        await failures
            .Where(failure => failure.LastFailure < forgetBefore)
            .Where(failure => failure.LockoutEnd == null || failure.LockoutEnd <= now)
            .ExecuteDeleteAsync(token);

        // Every lock before any count: a refused attempt adds a failure nowhere.
        if (await LocksOf(failures, attempt, now).AnyAsync(token))
            return null;

        foreach (var partition in attempt.Partitions)
        {
            if (!await this.CountFailure(attempt, partition, lockout.MaxFailedAttempts, lockout.Duration, fromFirstFailure: false, token))
                return null;
        }

        // Last: the ceiling counts only an attempt the client's and the device's lockouts let through.
        if (attempt.EveryClient
            && !await this.CountFailure(attempt, EveryClient, lockout.MaxFailedAttemptsPerEmail, lockout.EmailDuration, fromFirstFailure: true, token))
        {
            return null;
        }

        return attempt;
    }

    public async Task<bool> IsLockedOut(LoginAttempt attempt, CancellationToken token)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var lockout = options.Value.Lockout;

        var locked = await LocksOf(dbSession.Current.LoginFailures, attempt, now)
            .Select(static failure => failure.Client)
            .ToListAsync(token);

        foreach (var partition in locked)
        {
            if (string.Equals(partition, EveryClient, StringComparison.Ordinal))
                logger.LogWarning("Sign-in to an e-mail was locked for every client for {Duration} after {Attempts} failed passwords", lockout.EmailDuration, lockout.MaxFailedAttemptsPerEmail);
            else
                logger.LogWarning("Sign-in was locked for {Partition} for {Duration} after {Attempts} failed passwords", partition, lockout.Duration, lockout.MaxFailedAttempts);
        }

        return locked.Count > 0;
    }

    public async Task ForgetLoginAttempt(LoginAttempt attempt, CancellationToken token)
    {
        var now = attempt.Time;
        var partitions = attempt.Partitions;

        // The lock this attempt set goes; a lock a later parallel attempt set stays.
        await dbSession.Current.LoginFailures
            .Where(failure => failure.EmailHash == attempt.EmailHash)
            .Where(failure => partitions.Contains(failure.Client))
            .Where(failure => failure.LockoutEnd == null || failure.LockoutEnd <= now || failure.LastFailure == now)
            .ExecuteDeleteAsync(token);

        if (attempt.EveryClient)
            await this.GiveBackToTheCeiling(attempt, token);
    }

    /// <summary>
    /// The locks that refuse the attempt at <paramref name="now"/>.
    /// </summary>
    private static IQueryable<Data.Entities.LoginFailure> LocksOf(IQueryable<Data.Entities.LoginFailure> failures, LoginAttempt attempt, DateTime now)
    {
        var partitions = attempt.Partitions;

        return failures
            .Where(failure => failure.EmailHash == attempt.EmailHash)
            .Where(failure => partitions.Contains(failure.Client) || (attempt.EveryClient && failure.Client == EveryClient))
            .Where(failure => failure.LockoutEnd > now);
    }

    private static IQueryable<Data.Entities.LoginFailure> CeilingOf(IQueryable<Data.Entities.LoginFailure> failures, LoginAttempt attempt)
    {
        return failures
            .Where(failure => failure.EmailHash == attempt.EmailHash)
            .Where(static failure => failure.Client == EveryClient);
    }

    /// <summary>
    /// The ceiling counts failures: a success takes its own count back, and a lock it set at the ceiling.
    /// </summary>
    private async Task GiveBackToTheCeiling(LoginAttempt attempt, CancellationToken token)
    {
        var now = attempt.Time;
        var lockout = options.Value.Lockout;
        var ownLockoutEnd = now.Add(lockout.EmailDuration);
        var restored = lockout.MaxFailedAttemptsPerEmail - 1;

        var ceiling = CeilingOf(dbSession.Current.LoginFailures, attempt);

        await ceiling
            .Where(failure => failure.LockoutEnd == ownLockoutEnd || ((failure.LockoutEnd == null || failure.LockoutEnd <= now) && failure.FailedAttempts > 0))
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(static failure => failure.FailedAttempts, failure => failure.LockoutEnd == ownLockoutEnd ? restored : failure.FailedAttempts - 1)
                    .SetProperty(static failure => failure.LockoutEnd, failure => failure.LockoutEnd == ownLockoutEnd ? null : failure.LockoutEnd),
                token);

        // A row that holds no failure would keep a window start no unknown e-mail has.
        await ceiling
            .Where(static failure => failure.FailedAttempts == 0)
            .Where(failure => failure.LockoutEnd == null || failure.LockoutEnd <= now)
            .ExecuteDeleteAsync(token);
    }

    /// <summary>
    /// Counts a failure in one statement; <see langword="false"/> while the partition is locked. A last failure older
    /// than the lockout starts the count again; with <paramref name="fromFirstFailure"/> the first failure of the
    /// count does, so the count covers a fixed window.
    /// </summary>
    private async Task<bool> CountFailure(LoginAttempt attempt, string partition, int maxAttempts, TimeSpan duration, bool fromFirstFailure, CancellationToken token)
    {
        var now = attempt.Time;
        var lockoutEnd = now.Add(duration);
        var forgetBefore = now.Subtract(duration);
        var firstLocks = maxAttempts <= 1;

        var counted = await dbSession.Current.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO "LoginFailures" AS failure ("EmailHash", "Client", "FailedAttempts", "LockoutEnd", "LastFailure")
            VALUES ({attempt.EmailHash}, {partition}, {(firstLocks ? 0 : 1)}, {(firstLocks ? lockoutEnd : null)}, {now})
            ON CONFLICT ("EmailHash", "Client") DO UPDATE SET
                "FailedAttempts" = CASE
                    WHEN (CASE WHEN failure."LastFailure" < {forgetBefore} THEN 0 ELSE failure."FailedAttempts" END) + 1 >= {maxAttempts} THEN 0
                    ELSE (CASE WHEN failure."LastFailure" < {forgetBefore} THEN 0 ELSE failure."FailedAttempts" END) + 1
                END,
                "LockoutEnd" = CASE
                    WHEN (CASE WHEN failure."LastFailure" < {forgetBefore} THEN 0 ELSE failure."FailedAttempts" END) + 1 >= {maxAttempts} THEN {lockoutEnd}
                END,
                "LastFailure" = CASE WHEN {fromFirstFailure} AND failure."LastFailure" >= {forgetBefore} THEN failure."LastFailure" ELSE {now} END
            WHERE failure."LockoutEnd" IS NULL OR failure."LockoutEnd" <= {now}
            """,
            token);

        return counted > 0;
    }
}
