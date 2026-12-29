namespace EvilBrains.EvilCase.Ai;

/// <summary>
/// A model the key may use.
/// </summary>
public sealed record AiProviderModel
{
    public required string Id { get; init; }

    /// <summary>
    /// When the provider stops serving the model, in UTC; <see langword="null"/> until announced.
    /// </summary>
    public required DateTime? RetiresAt { get; init; }
}
