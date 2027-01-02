namespace EvilBrains.EvilCase.Evals.Generator;

/// <summary>
/// A line of text on a page, in points from its top left corner.
/// </summary>
internal sealed record PageText(string Text, double X, double Baseline, double Size, bool IsBold);
