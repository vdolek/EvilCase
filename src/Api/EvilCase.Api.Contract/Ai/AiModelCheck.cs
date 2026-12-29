namespace EvilBrains.EvilCase.Api.Contract.Ai;

public sealed record AiModelCheck
{
    /// <summary>
    /// The model exists and the key may use it.
    /// </summary>
    public required bool IsAvailable { get; init; }

    /// <summary>
    /// The end the provider announced; null without one.
    /// </summary>
    public DateTime? RetiresAt { get; init; }
}
