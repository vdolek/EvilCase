using EvilBrains.EvilCase.Ai;
using EvilBrains.EvilCase.Domain.Ai;

namespace EvilBrains.EvilCase.Tests.Ai;

internal static class TestAiOffer
{
    public const string Fast = "fast-1";

    public const string Strong = "strong-1";

    public const string Other = "other-1";

    public static AiModelOffer Create()
    {
        return new()
        {
            DefaultFastModel = Fast,
            DefaultStrongModel = Strong,
            Models = [Model(Fast, "Fast"), Model(Strong, "Strong"), Model(Other, "Other")],
        };
    }

    private static AiModel Model(string id, string name)
    {
        return new() { Id = id, Name = name, Prices = new() { Input = 1, CacheRead = 0.1m, CacheWrite = 1.25m, Output = 5 } };
    }
}
