namespace EvilBrains.EvilCase.Auth;

internal interface ILoginLockout
{
    /// <summary>
    /// Counts the attempt before the password is verified, so parallel guesses cannot outrun the lockout.
    /// <see langword="null"/> while the e-mail is locked out for this client; the password is then not verified.
    /// </summary>
    public Task<LoginAttempt?> CountLoginAttempt(string email, string clientPartition, Guid? knownDeviceId, CancellationToken token);

    /// <summary>
    /// After a wrong password: whether the e-mail is now locked out for this client.
    /// </summary>
    public Task<bool> IsLockedOut(LoginAttempt attempt, CancellationToken token);

    /// <summary>
    /// After a right password: forgets the client's and the device's failures and takes the attempt back from the
    /// e-mail's ceiling.
    /// </summary>
    public Task ForgetLoginAttempt(LoginAttempt attempt, CancellationToken token);
}
