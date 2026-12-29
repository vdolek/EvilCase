namespace EvilBrains.EvilCase.Auth;

/// <summary>
/// The role comes from the access token, so a change of it holds within the token's fifteen minutes.
/// </summary>
public static class AdminPolicy
{
    public const string Name = "Admin";
}
