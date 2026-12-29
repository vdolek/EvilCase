using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilCase.Data.Entities;

/// <summary>
/// The provider's API key, encrypted for its tenant (EC-0044). Its table has no history, so a replaced key is gone.
/// </summary>
[Index(nameof(TenantId), IsUnique = true)]
public sealed record TenantAiKey : ITenantEntity
{
    [Key]
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public Guid TenantId { get; init; }

    [MaxLength(1024)]
    public required byte[] Ciphertext { get; init; }

    public DateTime Created { get; init; }

    public DateTime? Updated { get; init; }
}
