using System.ComponentModel.DataAnnotations;
using EvilBrains.EvilCase.Domain.Ai;
using EvilBrains.EvilCase.Domain.Files;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilCase.Data.Entities;

/// <summary>
/// The text of one part of a file version and where it stands; the rows in <see cref="FileTextState.Pending"/> are the
/// queue. A version uploaded before texts were stored has no row. UserId is the user the work runs as.
/// </summary>
[Index(nameof(TenantId), nameof(FileVersionId), nameof(Part), IsUnique = true)]
public sealed record FileText : IUserOwnedEntity
{
    [Key]
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public Guid TenantId { get; init; }

    public Guid UserId { get; init; }

    public required Guid FileVersionId { get; init; }

    /// <summary>
    /// The path of the part inside the file, such as 2/3; empty for the file itself.
    /// </summary>
    [MaxLength(1024)]
    public string Part { get; init; } = "";

    /// <summary>
    /// The name of the part, with its folders in an archive; null for the file itself.
    /// </summary>
    [MaxLength(1024)]
    public string? PartName { get; init; }

    /// <summary>
    /// The unpacked size of the part; null for the file itself.
    /// </summary>
    public long? PartSizeBytes { get; init; }

    /// <summary>
    /// The file or part carries other files. It is taken out of the queue first, so its parts are known soon.
    /// </summary>
    public bool IsContainer { get; init; }

    /// <summary>
    /// The files of a container that got no text of their own because of the limits.
    /// </summary>
    public int LeftOutParts { get; init; }

    public FileTextState State { get; init; }

    public FileTextReason? Reason { get; init; }

    /// <summary>
    /// The pages of a PDF, once counted.
    /// </summary>
    public int? PageCount { get; init; }

    /// <summary>
    /// The upload asked that no model makes this text or the text of a part inside.
    /// </summary>
    public bool WithoutModel { get; init; }

    /// <summary>
    /// The model whose turn a pending text is; null until the file is read, or where code makes the text.
    /// </summary>
    public AiModelTier? ModelTier { get; init; }

    /// <summary>
    /// The only page the model transcribes again; null for the whole file.
    /// </summary>
    public int? Page { get; init; }

    /// <summary>
    /// What the model has transcribed so far, by page; null where nothing, or for a page that waits. A restart pays no page twice.
    /// </summary>
    public string?[]? FinishedPages { get; init; }

    /// <summary>
    /// The pages of the current wording that failed.
    /// </summary>
    public int FailedPages { get; init; }

    /// <summary>
    /// The attempts of the current run, the one under way included.
    /// </summary>
    public int Attempts { get; init; }

    /// <summary>
    /// A pending row is not taken before this moment.
    /// </summary>
    public required DateTime NextAttempt { get; init; }

    /// <summary>
    /// The worker that took the row holds it until this moment; the value tells its run from a later one.
    /// </summary>
    public DateTime? LeasedUntil { get; init; }

    public DateTime Created { get; init; }

    public DateTime? Updated { get; init; }

    public FileVersion? FileVersion { get; init; }

    public ICollection<FileTextVersion> Versions { get; init; } = [];
}
