using System.ComponentModel.DataAnnotations;

namespace EvilBrains.EvilCase.Auth;

internal sealed record LockoutSettings
{
    [Range(1, 100)]
    public required int MaxFailedAttempts { get; init; }

    [Required]
    public required TimeSpan Duration { get; init; }
}
