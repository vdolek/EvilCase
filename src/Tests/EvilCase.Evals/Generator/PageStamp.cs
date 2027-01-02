namespace EvilBrains.EvilCase.Evals.Generator;

/// <summary>
/// A round stamp, in points from the top left corner of the page.
/// </summary>
internal sealed record PageStamp(string Text, double CenterX, double CenterY, double Radius);
