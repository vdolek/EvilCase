namespace EvilBrains.EvilCase.Api.Contract.Files;

public sealed record MissingFileTextListResponse
{
    /// <summary>
    /// The files in upload order.
    /// </summary>
    public required IReadOnlyList<MissingFileTextItem> Items { get; init; }

    public required int TotalCount { get; init; }
}
