namespace EvilBrains.EvilCase.Domain.Ai;

public sealed record AiModel
{
    /// <summary>
    /// The provider's id of the model.
    /// </summary>
    public required string Id { get; init; }

    public required string Name { get; init; }

    public required AiPrices Prices { get; init; }

    public AiLongPrompt? LongPrompt { get; init; }
}
