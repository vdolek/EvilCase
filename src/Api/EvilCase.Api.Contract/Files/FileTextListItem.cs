using EvilBrains.EvilCase.Domain.Files;

namespace EvilBrains.EvilCase.Api.Contract.Files;

/// <summary>
/// A file version or a part inside it, and where its text stands.
/// </summary>
public sealed record FileTextListItem
{
    /// <summary>
    /// The path of the part, to be passed back as it is; empty for the file itself. 2/3 is the third file in the second one.
    /// </summary>
    public required string Part { get; init; }

    /// <summary>
    /// The name of the file, with its folders in an archive.
    /// </summary>
    public required string Name { get; init; }

    public required long SizeBytes { get; init; }

    public required FileTextState State { get; init; }

    public FileTextReason? Reason { get; init; }

    public required bool IsTextMissing { get; init; }

    /// <summary>
    /// The pages of a PDF, once counted.
    /// </summary>
    public int? PdfPageCount { get; init; }

    /// <summary>
    /// The number of the current text; null where there is none.
    /// </summary>
    public int? TextVersion { get; init; }

    /// <summary>
    /// Where the current text comes from; null where there is none.
    /// </summary>
    public FileTextSource? Source { get; init; }

    /// <summary>
    /// The characters of the current text; null where there is none.
    /// </summary>
    public int? Length { get; init; }

    /// <summary>
    /// Why the current text is flagged as giving instructions to an AI; null where it is not.
    /// </summary>
    public string? FlagReason { get; init; }

    /// <summary>
    /// The files in a container that got no text because they are past the limits.
    /// </summary>
    public int LeftOutParts { get; init; }
}
