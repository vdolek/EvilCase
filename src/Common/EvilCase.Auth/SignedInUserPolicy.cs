namespace EvilBrains.EvilCase.Auth;

/// <summary>
/// For what only a person decides: an API token does not satisfy it, whatever its scope.
/// </summary>
public static class SignedInUserPolicy
{
    public const string Name = "SignedInUser";
}
