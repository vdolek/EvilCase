using System.ComponentModel.DataAnnotations;

namespace EvilBrains.EvilCase.Auth;

internal sealed record JwtSettings
{
    [Required]
    public required string Issuer { get; init; }

    [Required]
    public required string Audience { get; init; }

    [Required]
    public required TimeSpan AccessTokenExpiration { get; init; }

    // HS256 rejects a key shorter than 256 bits at signing time, which would be the first request.
    [Required]
    [MinLength(32)]
    public required string Key { get; init; }
}
