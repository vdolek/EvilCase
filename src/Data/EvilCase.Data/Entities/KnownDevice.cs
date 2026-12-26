using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilCase.Data.Entities;

/// <summary>
/// A browser the user signed in from; its sign-in skips the e-mail's ceiling of failed passwords. Outside the
/// tenant like <see cref="RefreshToken"/>.
/// </summary>
[Index(nameof(TokenHash), IsUnique = true)]
[Index(nameof(UserId))]
public sealed record KnownDevice : IEntity
{
    [Key]
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public required Guid UserId { get; init; }

    /// <summary>
    /// SHA-256 of the token, hex.
    /// </summary>
    [MaxLength(64)]
    public required string TokenHash { get; init; }

    public DateTime Created { get; init; }

    public DateTime? Updated { get; init; }

    public required DateTime Expires { get; init; }

    public User? User { get; init; }
}
