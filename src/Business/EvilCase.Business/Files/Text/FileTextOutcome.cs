using EvilBrains.EvilCase.Data.Entities;
using EvilBrains.EvilCase.Domain.Ai;
using EvilBrains.EvilCase.Domain.Files;

namespace EvilBrains.EvilCase.Business.Files.Text;

/// <summary>
/// What a run over a file made: a text where the state is <see cref="FileTextState.Done"/>, otherwise why there is none or who makes it.
/// </summary>
internal sealed record FileTextOutcome
{
    public required FileTextState State { get; init; }

    public FileTextReason? Reason { get; init; }

    public FileTextNewWording? Wording { get; init; }

    public int? PageCount { get; init; }

    /// <summary>
    /// Where the state is <see cref="FileTextState.Pending"/>, the model that makes the text.
    /// </summary>
    public AiModelTier? ModelTier { get; init; }

    /// <summary>
    /// The page alone that was asked for, where <see cref="FinishedPages"/> are kept.
    /// </summary>
    public int? Page { get; init; }

    /// <summary>
    /// The pages paid for in a run that made no text; the same request goes on with them.
    /// </summary>
    public string?[]? FinishedPages { get; init; }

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
        return new FileTextOutcome { State = FileTextState.Done, Wording = new() { Text = text, Source = FileTextSource.File } };
    }

    public static FileTextOutcome NotTranscribed(FileTextReason reason, int? pageCount)
    {
        return new FileTextOutcome { State = FileTextState.NotTranscribed, Reason = reason, PageCount = pageCount };
    }

    /// <summary>
    /// The same outcome with what the run finished, for a request that asks for the same again.
    /// </summary>
    public FileTextOutcome Keeping(FileText text)
    {
        return text.FinishedPages is null ? this : this with { ModelTier = text.ModelTier, Page = text.Page, FinishedPages = text.FinishedPages };
    }

    public static FileTextOutcome Unreadable(FileTextReason reason)
    {
        return new FileTextOutcome { State = FileTextState.Unreadable, Reason = reason };
    }
}
