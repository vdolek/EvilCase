namespace EvilBrains.EvilCase.Api.Contract.Ai;

public sealed record AiModelItem
{
    public required string ModelId { get; init; }

    public required string Name { get; init; }
}
