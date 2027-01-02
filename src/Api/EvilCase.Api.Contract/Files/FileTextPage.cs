using EvilBrains.EvilCase.Domain.Files;

namespace EvilBrains.EvilCase.Api.Contract.Files;

/// <summary>
/// Where the text of a file version or of a part inside it stands and, where there is one, a page of it.
/// </summary>
public sealed record FileTextPage
{
    public required Guid FileId { get; init; }

    public required string FileName { get; init; }

    public required int Version { get; init; }

    /// <summary>
    /// The path of the part inside the file; empty for the file itself.
    /// </summary>
    public required string Part { get; init; }

    /// <summary>
    /// The name of the part; null for the file itself.
    /// </summary>
    public string? PartName { get; init; }

    public required FileTextState State { get; init; }

    /// <summary>
    /// Why there is no text, or why the last run left the text there was.
    /// </summary>
    public FileTextReason? Reason { get; init; }

    /// <summary>
    /// The pages of a PDF; null until counted and where they cannot be.
    /// </summary>
    public int? PdfPageCount { get; init; }

    /// <summary>
    /// Null where there is no text. A text being made again keeps the one it had.
    /// </summary>
    public FileTextVersionItem? TextVersion { get; init; }

    /// <summary>
    /// The page of the text, 1-based; not a page of the document.
    /// </summary>
    public required int Page { get; init; }

    public required int PageCount { get; init; }

    public string? Text { get; init; }
}
