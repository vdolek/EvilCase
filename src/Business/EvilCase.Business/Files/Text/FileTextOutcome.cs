using EvilBrains.EvilCase.Domain.Files;

namespace EvilBrains.EvilCase.Business.Files.Text;

/// <summary>
/// What a run over a file made: a text where the state is <see cref="FileTextState.Done"/>, otherwise why there is none.
/// </summary>
internal sealed record FileTextOutcome
{
    public required FileTextState State { get; init; }

    public FileTextReason? Reason { get; init; }

    public string? Text { get; init; }

    public int? PageCount { get; init; }

    /// <summary>
    /// The files the container carries, each to get a text of its own.
    /// </summary>
    public IReadOnlyList<FilePart> Parts { get; init; } = [];

    /// <summary>
    /// The files of the container past the limits.
    /// </summary>
    public int LeftOutParts { get; init; }

    public static FileTextOutcome Done(string text)
    {
        return new FileTextOutcome { State = FileTextState.Done, Text = text };
    }

    public static FileTextOutcome Unreadable(FileTextReason reason)
    {
        return new FileTextOutcome { State = FileTextState.Unreadable, Reason = reason };
    }
}
