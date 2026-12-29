namespace EvilBrains.EvilCase.Domain.Ai;

/// <summary>
/// US dollars per million tokens.
/// </summary>
public sealed record AiPrices
{
    /// <summary>
    /// Of the prompt outside the cache.
    /// </summary>
    public required decimal Input { get; init; }

    public required decimal CacheRead { get; init; }

    public required decimal CacheWrite { get; init; }

    public required decimal Output { get; init; }
}
