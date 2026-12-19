using System.ComponentModel.DataAnnotations;

namespace EvilBrains.EvilCase.Auth;

/// <summary>
/// Blank counts as unset: compose's ${VAR:-} hands over an empty string the attributes would otherwise
/// refuse at start.
/// </summary>
internal sealed record SeedSettings
{
    [EmailAddress]
    [StringLength(256)]
    public string? Email
    {
        get;
        init => field = Unset(value);
    }

    [StringLength(128, MinimumLength = 12)]
    public string? Password
    {
        get;
        init => field = Unset(value);
    }

    private static string? Unset(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }
}
