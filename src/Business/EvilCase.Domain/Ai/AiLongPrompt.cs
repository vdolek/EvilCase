namespace EvilBrains.EvilCase.Domain.Ai;

/// <summary>
/// The prices of a whole call whose prompt, cached tokens included, is longer than <see cref="OverTokens"/>.
/// </summary>
public sealed record AiLongPrompt
{
    public required long OverTokens { get; init; }

    public required AiPrices Prices { get; init; }
}
