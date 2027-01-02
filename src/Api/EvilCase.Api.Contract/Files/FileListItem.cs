using EvilBrains.EvilCase.Domain.Files;

namespace EvilBrains.EvilCase.Api.Contract.Files;

public sealed record FileListItem
{
    public required Guid FileId { get; init; }

    public required string FileName { get; init; }

    /// <summary>
    /// The main file of its act; an act has at most one.
    /// </summary>
    public bool IsMain { get; init; }

    public required long SizeBytes { get; init; }

    /// <summary>
    /// When the current version was uploaded.
    /// </summary>
    public required DateTime Created { get; init; }

    /// <summary>
    /// The number of the file's current version, its highest.
    /// </summary>
    public required int Version { get; init; }

    public required int VersionCount { get; init; }

    /// <summary>
    /// The signature (p7s) that by name signs this file: the only file of the same act named this file's name
    /// and .p7s, where no other file there carries this name. Set in a file list; the signers say whether it is
    /// detached.
    /// </summary>
    public Guid? SignatureFileId { get; init; }

    /// <summary>
    /// The current version, or a part of it, has no text although its format can carry one.
    /// </summary>
    public bool IsTextMissing { get; init; }

    /// <summary>
    /// The text of the current version, or of a part of it, is flagged as giving instructions to an AI.
    /// </summary>
    public bool IsFlagged { get; init; }

    /// <summary>
    /// Where the text of the current version stands, its parts aside; null for a version uploaded before texts were stored.
    /// </summary>
    public FileTextState? TextState { get; init; }
}
