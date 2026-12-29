namespace EvilBrains.EvilCase.App.Components.Ec;

/// <summary>
/// One choice of an <see cref="EcSelect{TValue}"/>.
/// </summary>
public sealed record EcSelectOption<TValue>(TValue Value, string Text)
{
    /// <summary>
    /// The icon before the text; a choice without one carries a dot in its tone.
    /// </summary>
    public string? Icon { get; init; }

    /// <summary>
    /// The colour of the icon; muted without one.
    /// </summary>
    public EcBadgeTone? Tone { get; init; }
}
