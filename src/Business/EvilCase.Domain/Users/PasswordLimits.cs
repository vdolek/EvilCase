namespace EvilBrains.EvilCase.Domain.Users;

/// <summary>
/// The length of a password a user sets. The maximum matches the sign-in's.
/// </summary>
public static class PasswordLimits
{
    public const int MinLength = 12;

    public const int MaxLength = 128;
}
