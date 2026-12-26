using System.Diagnostics;

namespace EvilBrains.EvilCase.Business.Tracing;

/// <summary>
/// The spans of our own code: a run on the background starts its trace, one inside a request joins it.
/// </summary>
public static class Spans
{
    public const string SourceName = "EvilBrains.EvilCase";

    public static readonly ActivitySource Source = new(SourceName);
}
