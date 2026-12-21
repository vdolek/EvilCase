using System.ComponentModel.DataAnnotations;

namespace EvilBrains.EvilCase.Auth;

internal sealed record RefreshTokenSettings
{
    [Required]
    public required TimeSpan Expiration { get; init; }

    /// <summary>
    /// The ceiling on a whole rotation chain, fixed at sign-in.
    /// </summary>
    [Required]
    public required TimeSpan SessionExpiration { get; init; }
}
