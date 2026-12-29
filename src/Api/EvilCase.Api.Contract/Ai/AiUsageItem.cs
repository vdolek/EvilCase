using EvilBrains.EvilCase.Domain.Ai;

namespace EvilBrains.EvilCase.Api.Contract.Ai;

/// <summary>
/// The calls of one model for one purpose.
/// </summary>
public sealed record AiUsageItem
{
    public required AiPurpose Purpose { get; init; }

    /// <summary>
    /// The name of the model, its id once the application lost its price.
    /// </summary>
    public required string Model { get; init; }

    public required int Calls { get; init; }

    /// <summary>
    /// The whole prompts, cached tokens included.
    /// </summary>
    public required long InputTokens { get; init; }

    public required long OutputTokens { get; init; }

    /// <summary>
    /// USD, unrounded.
    /// </summary>
    public required decimal Cost { get; init; }
}
