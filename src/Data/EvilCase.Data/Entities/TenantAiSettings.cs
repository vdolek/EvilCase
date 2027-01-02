using System.ComponentModel.DataAnnotations;
using EvilBrains.EvilCase.Domain.Ai;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilCase.Data.Entities;

/// <summary>
/// How the tenant uses the AI assistant. Belongs to the tenant like a contact; a tenant that never saved anything has no
/// row.
/// </summary>
[Index(nameof(TenantId), IsUnique = true)]
public sealed record TenantAiSettings : ITenantEntity
{
    [Key]
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public Guid TenantId { get; init; }

    /// <summary>
    /// Never true without a key and a cap.
    /// </summary>
    public required bool IsEnabled { get; init; }

    public required AiProvider Provider { get; init; }

    /// <summary>
    /// USD one spend period may cost.
    /// </summary>
    [Precision(10, 2)]
    public required decimal MonthlyCap { get; init; }

    /// <summary>
    /// The spend period repeats monthly from here, by Prague clocks.
    /// </summary>
    public required DateTime PeriodStart { get; init; }

    [MaxLength(128)]
    public required string FastModel { get; init; }

    [MaxLength(128)]
    public required string StrongModel { get; init; }

    /// <summary>
    /// Which of the two reads a PDF or an image on its own after the upload.
    /// </summary>
    public required AiModelTier TranscriptionModel { get; init; }

    /// <summary>
    /// Whether every new text of a file is checked for instructions meant for an AI.
    /// </summary>
    public required bool IsScreeningEnabled { get; init; }

    /// <summary>
    /// The last characters of the key in <see cref="TenantAiKey"/>; null while there is none.
    /// </summary>
    [MaxLength(4)]
    public string? KeyHint { get; init; }

    public DateTime? KeySaved { get; init; }

    /// <summary>
    /// What the last answer of the provider was, where it stops every call; a call that passes clears it.
    /// </summary>
    public AiProviderStop? ProviderStop { get; init; }

    public DateTime Created { get; init; }

    public DateTime? Updated { get; init; }
}
