namespace EvilBrains.EvilCase.Domain.Ai;

public static class AiPricing
{
    private const decimal PricedTokens = 1_000_000;

    /// <summary>
    /// US dollars for one call, unrounded.
    /// </summary>
    public static decimal Cost(AiModel model, AiTokens tokens)
    {
        var prompt = tokens.Input + tokens.CacheRead + tokens.CacheWrite;
        var prices = model.LongPrompt is { } longPrompt && prompt > longPrompt.OverTokens ? longPrompt.Prices : model.Prices;

        var cost = (tokens.Input * prices.Input)
            + (tokens.CacheRead * prices.CacheRead)
            + (tokens.CacheWrite * prices.CacheWrite)
            + (tokens.Output * prices.Output);

        return cost / PricedTokens;
    }
}
