using DocumentFormat.OpenXml.Wordprocessing;

namespace EvilBrains.EvilCase.Business.Files.Text;

/// <summary>
/// One level of a numbering as its instance changes it.
/// </summary>
internal sealed record DocxNumberingLevel
{
    /// <summary>
    /// The label with %1 to %9 in the place of the numbers.
    /// </summary>
    public required string Text { get; init; }

    public required NumberFormatValues? Format { get; init; }

    public required int Start { get; init; }

    /// <summary>
    /// The instance sets the start itself, so its first paragraph counts from it.
    /// </summary>
    public required bool IsRestarted { get; init; }

    /// <summary>
    /// The numbers of the levels above are written as decimals.
    /// </summary>
    public required bool IsLegal { get; init; }

    /// <summary>
    /// A paragraph on any of this many first levels restarts the count; 0 never does.
    /// </summary>
    public required int RestartAfter { get; init; }
}
