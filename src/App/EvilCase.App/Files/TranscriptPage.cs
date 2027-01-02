namespace EvilBrains.EvilCase.App.Files;

/// <summary>
/// A page of a transcript whose button was pressed, and where a menu opens at it: CSS pixels from the right edge of the
/// window and from its top or its bottom, whichever has the room.
/// </summary>
public sealed record TranscriptPage(int Number, double Right, double? Top, double? Bottom)
{
    public string Style => $"--ec-menu-right: {Pixels(this.Right)}; --ec-menu-top: {Pixels(this.Top)}; --ec-menu-bottom: {Pixels(this.Bottom)}";

    private static string Pixels(double? value)
    {
        return value is { } pixels ? string.Create(CultureInfo.InvariantCulture, $"{pixels}px") : "auto";
    }
}
