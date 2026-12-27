using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilCase.Data.Entities;

/// <summary>
/// Failed passwords for one e-mail from one client, known to be a user's or not. Outside the tenant: it is counted
/// before a tenant is known.
/// </summary>
[PrimaryKey(nameof(EmailHash), nameof(Client))]
[Index(nameof(LastFailure))]
public sealed record LoginFailure
{
    /// <summary>
    /// SHA-256 of the normalized e-mail, hex: what was typed is not stored in plain text, though a guessable e-mail
    /// can be matched to its hash.
    /// </summary>
    [MaxLength(64)]
    public required string EmailHash { get; init; }

    [MaxLength(64)]
    public required string Client { get; init; }

    public required int FailedAttempts { get; init; }

    public DateTime? LockoutEnd { get; init; }

    /// <summary>
    /// The latest failure; in the partition of every client the first failure of the current count.
    /// </summary>
    public required DateTime LastFailure { get; init; }
}
