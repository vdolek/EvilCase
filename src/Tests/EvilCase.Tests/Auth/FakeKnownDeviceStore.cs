using EvilBrains.EvilCase.Auth;
using EvilBrains.EvilCase.Data.Entities;

namespace EvilBrains.EvilCase.Tests.Auth;

internal sealed class FakeKnownDeviceStore : IKnownDeviceStore
{
    /// <summary>
    /// The token hash the last renewal replaced.
    /// </summary>
    public string? Replaced { get; private set; }

    public async Task<Guid?> FindKnownDevice(string email, string tokenHash, DateTime now, CancellationToken token)
    {
        return null;
    }

    public async Task RenewKnownDevice(KnownDevice device, string? presentedTokenHash, int limit, DateTime now, CancellationToken token)
    {
        this.Replaced = presentedTokenHash;
    }
}
