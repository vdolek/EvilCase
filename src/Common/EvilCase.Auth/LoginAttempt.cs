namespace EvilBrains.EvilCase.Auth;

internal enum LoginAttempt
{
    /// <summary>
    /// The account is locked or the row is gone; the attempt was not counted.
    /// </summary>
    Refused = 0,

    Counted = 1,

    /// <summary>
    /// This attempt reached the ceiling and locked the account.
    /// </summary>
    LockedOut = 2,
}
