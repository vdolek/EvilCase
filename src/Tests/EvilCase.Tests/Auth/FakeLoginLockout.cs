using EvilBrains.EvilCase.Auth;

namespace EvilBrains.EvilCase.Tests.Auth;

/// <summary>
/// Locks nothing; the lockout is tested on the database.
/// </summary>
internal sealed class FakeLoginLockout : ILoginLockout
{
    public async Task<LoginAttempt?> CountLoginAttempt(string email, string clientPartition, Guid? knownDeviceId, CancellationToken token)
    {
        return new() { EmailHash = email, Partitions = Partitions(clientPartition), EveryClient = true, Time = DateTime.UtcNow };
    }

    private static string[] Partitions(params string[] partitions)
    {
        return partitions;
    }

    public async Task<bool> IsLockedOut(LoginAttempt attempt, CancellationToken token)
    {
        return false;
    }

    public Task ForgetLoginAttempt(LoginAttempt attempt, CancellationToken token)
    {
        return Task.CompletedTask;
    }
}
