using EvilBrains.EvilCase.Data.Entities;
using EvilBrains.EvilCase.Domain.Files;

namespace EvilBrains.EvilCase.Business.Files.Text;

internal sealed record FileTextRow
{
    public required FileText Text { get; init; }

    /// <summary>
    /// The number of the current wording.
    /// </summary>
    public required int? Number { get; init; }

    /// <summary>
    /// The source of the current wording.
    /// </summary>
    public required FileTextSource? Source { get; init; }

    /// <summary>
    /// The characters of the current wording.
    /// </summary>
    public required int? Length { get; init; }

    /// <summary>
    /// Why the current wording is flagged.
    /// </summary>
    public required string? FlagReason { get; init; }
}
