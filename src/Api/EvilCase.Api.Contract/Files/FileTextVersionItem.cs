using EvilBrains.EvilCase.Domain.Files;

namespace EvilBrains.EvilCase.Api.Contract.Files;

/// <summary>
/// One wording of the text of a file version.
/// </summary>
public sealed record FileTextVersionItem
{
    public required int Number { get; init; }

    public required FileTextSource Source { get; init; }

    /// <summary>
    /// The name of the model that transcribed it; null for any other source.
    /// </summary>
    public string? Model { get; init; }

    /// <summary>
    /// The characters of the whole text, every page together.
    /// </summary>
    public required int Length { get; init; }

    public required DateTime Created { get; init; }

    public required string AuthorEmail { get; init; }
}
