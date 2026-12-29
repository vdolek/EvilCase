namespace EvilBrains.EvilCase.Domain.Ai;

/// <summary>
/// The tokens of one call. The kinds do not overlap; the prompt is the sum of the first three.
/// </summary>
public sealed record AiTokens
{
    public required long Input { get; init; }

    public required long CacheRead { get; init; }

    public required long CacheWrite { get; init; }

    public required long Output { get; init; }
}
