using EvilBrains.EvilCase.Domain.Ai;

namespace EvilBrains.EvilCase.Ai;

internal sealed record AiSettings
{
    public const string Section = "EvilBrains:EvilCase:Ai";

    public IReadOnlyDictionary<AiProvider, AiModelOffer> Providers { get; init; } = new Dictionary<AiProvider, AiModelOffer>();
}
