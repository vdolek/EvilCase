using EvilBrains.EvilCase.Ai;
using EvilBrains.EvilCase.Domain.Ai;
using EvilBrains.EvilCase.Tests.Hosting;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;

namespace EvilBrains.EvilCase.Tests.Ai;

/// <summary>
/// Calls the real provider with the key in <c>EVILCASE_AI_TEST_KEY</c>. The call costs money, so the tests run only
/// when a filter names them, by hand and never in CI.
/// </summary>
[Explicit("Calls the provider and costs money")]
public class AiProviderLiveTests
{
    private EvilCaseHost host = null!;

    [OneTimeSetUp]
    public void StartHost()
    {
        this.host = new EvilCaseHost();
    }

    [OneTimeTearDown]
    public void StopHost()
    {
        this.host.Dispose();
    }

    [Test]
    public async Task TheProviderServesEveryModelOfTheOffer()
    {
        var gateway = this.host.Services.GetRequiredService<IAiGateway>();
        var served = await gateway.ListModels(AiProvider.Anthropic, Key(), CancellationToken.None);

        Assert.That(
            gateway.GetOffer(AiProvider.Anthropic).Models.Select(static model => model.Id),
            Is.SubsetOf(served.Select(static model => model.Id)));
    }

    [Test]
    public async Task ACallAnswersAndCountsItsTokens()
    {
        var gateway = this.host.Services.GetRequiredService<IAiGateway>();
        using var client = gateway.CreateChatClient(AiProvider.Anthropic, Key(), gateway.GetOffer(AiProvider.Anthropic).DefaultFastModel);

        var response = await client.GetResponseAsync("Answer with one word: hello.", new ChatOptions { MaxOutputTokens = 256 });
        var tokens = gateway.ReadTokens(AiProvider.Anthropic, response.Usage!);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Text, Is.Not.Empty);
            Assert.That(tokens.Input, Is.Positive);
            Assert.That(tokens.Output, Is.Positive);
        }
    }

    private static string Key()
    {
        return Environment.GetEnvironmentVariable("EVILCASE_AI_TEST_KEY") is { Length: > 0 } key
            ? key
            : throw new IgnoreException("EVILCASE_AI_TEST_KEY is not set.");
    }
}
