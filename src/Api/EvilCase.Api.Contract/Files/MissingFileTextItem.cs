namespace EvilBrains.EvilCase.Api.Contract.Files;

/// <summary>
/// A file whose current version misses its text or the text of a part inside it.
/// </summary>
public sealed record MissingFileTextItem
{
    public required Guid FileId { get; init; }

    public required string FileName { get; init; }

    public required int Version { get; init; }

    public required Guid ActId { get; init; }

    public required string ActTitle { get; init; }

    public required Guid CaseId { get; init; }

    public required string CaseTitle { get; init; }

    /// <summary>
    /// Only the texts that are missing; the one of the file itself has an empty part.
    /// </summary>
    public IReadOnlyList<FileTextListItem> Texts { get; init; } = [];
}
