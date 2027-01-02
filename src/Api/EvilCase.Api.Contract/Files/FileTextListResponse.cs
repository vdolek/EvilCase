namespace EvilBrains.EvilCase.Api.Contract.Files;

/// <summary>
/// The texts of a file version: the file itself first, then the files it carries, each after the one it is in.
/// </summary>
public sealed record FileTextListResponse
{
    public required int Version { get; init; }

    /// <summary>
    /// False while a container waits to be read, so more parts may come.
    /// </summary>
    public required bool IsUnpacked { get; init; }

    public required IReadOnlyList<FileTextListItem> Items { get; init; }
}
