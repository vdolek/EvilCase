using System.ComponentModel.DataAnnotations;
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
    /// The path of the part inside the file; empty for the file itself.
    /// </summary>
    [MaxLength(1024)]
    public string Part { get; init; } = "";

    public FileTextState State { get; init; }

    public FileTextReason? Reason { get; init; }

    /// <summary>
    /// The pages of a PDF, once counted.
    /// </summary>
    public int? PageCount { get; init; }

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
