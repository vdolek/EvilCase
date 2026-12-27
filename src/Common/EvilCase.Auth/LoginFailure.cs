namespace EvilBrains.EvilCase.Auth;

public enum LoginFailure
{
    /// <summary>
    /// Unknown e-mail or wrong password. The caller must not be told which.
    /// </summary>
    InvalidCredentials = 0,

    /// <summary>
    /// Safe to report: a known and an unknown e-mail are locked alike.
    /// </summary>
    LockedOut = 1,
}
