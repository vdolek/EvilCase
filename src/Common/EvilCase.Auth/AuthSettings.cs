using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;

namespace EvilBrains.EvilCase.Auth;

internal sealed record AuthSettings
{
    [Required]
    [ValidateObjectMembers]
    public required JwtSettings Jwt { get; init; }

    [Required]
    [ValidateObjectMembers]
    public required RefreshTokenSettings RefreshToken { get; init; }

    [Required]
    [ValidateObjectMembers]
    public required LockoutSettings Lockout { get; init; }

    [ValidateObjectMembers]
    public SeedSettings? Seed { get; init; }
}
