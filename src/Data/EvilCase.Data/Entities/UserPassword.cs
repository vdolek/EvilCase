using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilCase.Data.Entities;

/// <summary>
/// The user's password hash (EC-0045). Its table has no history, so a replaced hash is gone. Outside the tenant like
/// <see cref="RefreshToken"/>: sign-in reads it before a tenant is known.
/// </summary>
[Index(nameof(UserId), IsUnique = true)]
public sealed record UserPassword : IEntity
{
    [Key]
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public Guid UserId { get; init; }

    // The Identity V3 encoding is 84 characters; the headroom is for another format.
    [MaxLength(256)]
    public required string Hash { get; init; }

    public DateTime Created { get; init; }

    public DateTime? Updated { get; init; }
}
