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

    /// <summary>
    /// Why the text is flagged as giving instructions to an AI; null where it is not. The flag is only a signal: the check can
    /// miss an instruction, may not have come yet, or be off.
    /// </summary>
    public string? FlagReason { get; init; }

    /// <summary>
    /// Whether the check for instructions to an AI is still to come.
    /// </summary>
    public bool IsCheckPending { get; init; }
}
