using System.Security.Claims;
using EvilBrains.EvilCase.Api.Contract.User;
using EvilBrains.EvilCase.Domain.ApiTokens;

namespace EvilBrains.EvilCase.Auth;

/// <summary>
/// Authenticates by an API token alone: neither the cookie nor a JWT satisfies it.
/// </summary>
public static class ApiTokenPolicy
{
    public const string Name = "ApiToken";

    /// <summary>
    /// Only a read-write token writes; a read-only token and a missing scope do not.
    /// </summary>
    public static bool CanWrite(ClaimsPrincipal? user)
    {
        return string.Equals(user?.FindFirstValue(AuthClaims.ApiTokenScope), nameof(ApiTokenScope.ReadWrite), StringComparison.Ordinal);
    }
}
