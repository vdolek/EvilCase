using EvilBrains.EvilCase.Domain.Ai;

namespace EvilBrains.EvilCase.Tests.Ai;

public class AiPricingTests
{
    private static readonly AiModel Model = new()
    {
        Id = "model",
        Name = "Model",
        Prices = new() { Input = 0.1m, CacheRead = 0.01m, CacheWrite = 0.125m, Output = 0.5m },
        LongPrompt = new()
        {
            OverTokens = 100_000,
            Prices = new() { Input = 0.5m, CacheRead = 0.05m, CacheWrite = 0.625m, Output = 2.5m },
        },
    };

    [Test]
    public void EveryKindOfTokenHasItsPrice()
    {
        var cost = AiPricing.Cost(Model, Tokens(input: 1000, cacheRead: 2000, cacheWrite: 3000, output: 4000));

        Assert.That(cost, Is.EqualTo(0.0001m + 0.00002m + 0.000375m + 0.002m));
    }

    [TestCase(100_000, "0.0105")]
    [TestCase(100_001, "0.0525005")]
    public void APromptOverTheLimitPaysTheHigherPriceForTheWholeCall(int input, decimal expected)
    {
        Assert.That(AiPricing.Cost(Model, Tokens(input, output: 1000)), Is.EqualTo(expected));
    }

    [Test]
    public void CachedTokensCountIntoTheLengthOfThePrompt()
    {
        var cost = AiPricing.Cost(Model, Tokens(input: 1, cacheRead: 99_999, cacheWrite: 1));

        Assert.That(cost, Is.EqualTo((0.5m + (99_999 * 0.05m) + 0.625m) / 1_000_000));
    }

    [Test]
    public void AModelWithoutAHigherPriceKeepsItsOwn()
    {
        Assert.That(AiPricing.Cost(Model with { LongPrompt = null }, Tokens(input: 1_000_000)), Is.EqualTo(0.1m));
    }

    private static AiTokens Tokens(long input = 0, long cacheRead = 0, long cacheWrite = 0, long output = 0)
    {
        return new() { Input = input, CacheRead = cacheRead, CacheWrite = cacheWrite, Output = output };
    }
}
