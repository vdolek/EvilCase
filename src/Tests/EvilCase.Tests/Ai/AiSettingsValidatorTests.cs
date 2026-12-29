using EvilBrains.EvilCase.Ai;
using EvilBrains.EvilCase.Domain.Ai;

namespace EvilBrains.EvilCase.Tests.Ai;

public class AiSettingsValidatorTests
{
    private static readonly AiPrices Prices = new() { Input = 1, CacheRead = 0.1m, CacheWrite = 1.25m, Output = 5 };

    private static readonly AiModel Model = new() { Id = "model", Name = "Model", Prices = Prices };

    [Test]
    public void APricedOfferPasses()
    {
        Assert.That(IsValid([Model with { LongPrompt = new() { OverTokens = 1000, Prices = Prices } }]), Is.True);
    }

    [TestCaseSource(nameof(UnusableModels))]
    public void AModelWithoutAPriceStopsTheStart(AiModel model)
    {
        Assert.That(IsValid([model]), Is.False, "a call of the model would cost nothing against the cap");
    }

    [Test]
    public void ADefaultOutsideTheModelsStopsTheStart()
    {
        Assert.That(IsValid([Model with { Id = "other" }]), Is.False);
    }

    [Test]
    public void AProviderWithoutModelsStopsTheStart()
    {
        Assert.That(new AiSettingsValidator().Validate(name: null, new()).Failed, Is.True);
    }

    private static bool IsValid(IReadOnlyList<AiModel> models)
    {
        var offer = new AiModelOffer { DefaultFastModel = "model", DefaultStrongModel = "model", Models = models };
        var settings = new AiSettings { Providers = new Dictionary<AiProvider, AiModelOffer> { [AiProvider.Anthropic] = offer } };

        return new AiSettingsValidator().Validate(name: null, settings).Succeeded;
    }

    private static IEnumerable<AiModel> UnusableModels()
    {
        yield return Model with { Prices = null! };
        yield return Model with { Prices = Prices with { Output = 0 } };
        yield return Model with { LongPrompt = new() { OverTokens = 1000, Prices = Prices with { Input = 0 } } };
    }
}
