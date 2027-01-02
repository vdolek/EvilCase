using System.ComponentModel.DataAnnotations;
using EvilBrains.EvilCase.Domain.Files;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilCase.Data.Entities;

/// <summary>
/// One wording of a text; the highest Number is the current one. Rows are only added and go with the file version.
/// </summary>
[Index(nameof(TenantId), nameof(FileTextId), nameof(Number), IsUnique = true)]
public sealed record FileTextVersion : IUserOwnedEntity
{
    [Key]
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public Guid TenantId { get; init; }

    public Guid UserId { get; init; }

    public required Guid FileTextId { get; init; }

    public required int Number { get; init; }

    public required string Text { get; init; }

    /// <summary>
    /// In Unicode characters, as the database counts them.
    /// </summary>
    public required int Length { get; init; }

    public required FileTextSource Source { get; init; }

    /// <summary>
    /// The id of the model that transcribed it.
    /// </summary>
    [MaxLength(128)]
    public string? Model { get; init; }

    /// <summary>
    /// The version of the prompt it was transcribed with.
    /// </summary>
    [MaxLength(16)]
    public string? PromptVersion { get; init; }

    public DateTime Created { get; init; }

    public DateTime? Updated { get; init; }

    public FileText? FileText { get; init; }
}
