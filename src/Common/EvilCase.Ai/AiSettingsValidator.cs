using EvilBrains.EvilCase.Domain.Ai;
using Microsoft.Extensions.Options;

namespace EvilBrains.EvilCase.Ai;

internal sealed class AiSettingsValidator : IValidateOptions<AiSettings>
{
    public ValidateOptionsResult Validate(string? name, AiSettings options)
    {
        var failures = Enum.GetValues<AiProvider>()
            .SelectMany(provider => Failures(provider, options.Providers.GetValueOrDefault(provider)))
            .ToList();

        return failures.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(failures);
    }

    private static IEnumerable<string> Failures(AiProvider provider, AiModelOffer? offer)
    {
        var key = $"{AiSettings.Section}:{nameof(AiSettings.Providers)}:{provider}";

        // Bound from the configuration, where a missing value leaves a required member null or zero.
        if (offer?.Models is not { Count: > 0 } models)
        {
            yield return $"{key} needs its models.";
            yield break;
        }

        foreach (var model in models)
        {
            if (string.IsNullOrWhiteSpace(model.Id) || string.IsNullOrWhiteSpace(model.Name))
                yield return $"{key} needs {nameof(model.Id)} and {nameof(model.Name)} of every model.";

            if (!IsPriced(model.Prices) || (model.LongPrompt is { } longPrompt && (longPrompt.OverTokens <= 0 || !IsPriced(longPrompt.Prices))))
                yield return $"{key} needs a price above zero for every kind of token of {model.Id}.";
        }

        if (models.Select(static model => model.Id).ToHashSet(StringComparer.Ordinal).Count != models.Count)
            yield return $"{key} names a model twice.";
        else if (offer.FindModel(offer.DefaultFastModel) is null || offer.FindModel(offer.DefaultStrongModel) is null)
            yield return $"{key} needs {nameof(offer.DefaultFastModel)} and {nameof(offer.DefaultStrongModel)} from its models.";
    }

    private static bool IsPriced(AiPrices? prices)
    {
        return prices is { Input: > 0, CacheRead: > 0, CacheWrite: > 0, Output: > 0 };
    }
}
