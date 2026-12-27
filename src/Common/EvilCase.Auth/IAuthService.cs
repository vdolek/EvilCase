namespace EvilBrains.EvilCase.Auth;

public interface IAuthService
{
    public Task<LoginResult> Login(string email, string password, ClientInfo client, CancellationToken token);

    public Task<RefreshResult> Refresh(string refreshToken, ClientInfo client, CancellationToken token);

    public Task SignOut(string refreshToken, CancellationToken token);

    public Task SignOutEverywhere(Guid userId, CancellationToken token);

    /// <summary>
    /// Ends every session of the user but <paramref name="keptAuthSessionId"/>, the caller's own; all of them
    /// where it is null. A wrong current password counts toward no lockout.
    /// </summary>
    public Task<PasswordChangeOutcome> ChangePassword(
        Guid userId,
        string currentPassword,
        string newPassword,
        Guid? keptAuthSessionId,
        CancellationToken token);
}
