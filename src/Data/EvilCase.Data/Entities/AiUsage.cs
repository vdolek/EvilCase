using System.ComponentModel.DataAnnotations;
using EvilBrains.EvilCase.Domain.Ai;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilCase.Data.Entities;

/// <summary>
/// One answered call of a model. A trigger refuses to change or delete a row, so the spend of any period can be
/// counted again.
/// </summary>
[Index(nameof(TenantId), nameof(Created))]
public sealed record AiUsage : IUserOwnedEntity
{
    [Key]
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public Guid TenantId { get; init; }

    public Guid UserId { get; init; }

    public required AiPurpose Purpose { get; init; }

    public required AiProvider Provider { get; init; }

    [MaxLength(128)]
    public required string Model { get; init; }

    /// <summary>
    /// The prompt outside the cache.
    /// </summary>
    public required long InputTokens { get; init; }

    public required long CacheReadTokens { get; init; }

    public required long CacheWriteTokens { get; init; }

    public required long OutputTokens { get; init; }

    /// <summary>
    /// US dollars by the price list at the time of the call.
    /// </summary>
    [Precision(20, 10)]
    public required decimal Cost { get; init; }

    public DateTime Created { get; init; }

    public DateTime? Updated { get; init; }
}
