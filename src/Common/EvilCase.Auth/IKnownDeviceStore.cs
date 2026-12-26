using EvilBrains.EvilCase.Data.Entities;

namespace EvilBrains.EvilCase.Auth;

internal interface IKnownDeviceStore
{
    /// <summary>
    /// The unexpired device with this token hash, where it belongs to the user with this normalized e-mail.
    /// </summary>
    public Task<Guid?> FindKnownDevice(string email, string tokenHash, DateTime now, CancellationToken token);

    /// <summary>
    /// Adds the device in place of the presented one; drops the user's expired devices and the oldest past the limit.
    /// </summary>
    public Task RenewKnownDevice(KnownDevice device, string? presentedTokenHash, int limit, DateTime now, CancellationToken token);
}
