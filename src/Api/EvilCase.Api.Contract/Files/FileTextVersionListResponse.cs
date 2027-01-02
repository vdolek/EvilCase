namespace EvilBrains.EvilCase.Api.Contract.Files;

public sealed record FileTextVersionListResponse
{
    /// <summary>
    /// The wordings, newest first; empty where there is no text.
    /// </summary>
    public required IReadOnlyList<FileTextVersionItem> Items { get; init; }
}
