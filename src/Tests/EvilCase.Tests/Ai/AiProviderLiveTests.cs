using EvilBrains.EvilCase.Ai;
using EvilBrains.EvilCase.Business.Ai;
using EvilBrains.EvilCase.Domain.Ai;
using EvilBrains.EvilCase.Tests.Data;
using EvilBrains.EvilCase.Tests.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;

namespace EvilBrains.EvilCase.Tests.Ai;

/// <summary>
/// Calls the real provider with the key in <c>EVILCASE_AI_TEST_KEY</c>. The calls cost money, so the tests run only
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

    [Test]
    public async Task ACallOfATenantIsRecordedAndTheCapStopsTheNext()
    {
        var gateway = this.host.Services.GetRequiredService<IAiGateway>();
        var offer = gateway.GetOffer(AiProvider.Anthropic);

        await using var tenant = await TestTenant.Create(asHost: true);
        await using var services = new TestAiServices(gateway, TimeProvider.System);
        await services.SwitchOn(tenant, Key(), cap: 1, offer.DefaultFastModel, offer.DefaultStrongModel);

        using var client = await services.CreateClient(tenant);
        await client.GetResponseAsync("Answer with one word: hello.", new ChatOptions { MaxOutputTokens = 256 });

        var usage = await tenant.Context.AiUsages.SingleAsync();

        tenant.Context.AiUsages.Add(usage with { Id = Guid.CreateVersion7(), Cost = 1 });
        await tenant.Context.SaveChangesAsync();

        var exception = await Assert.ThrowsAsync<AiRefusedException>(async () => await client.GetResponseAsync("Answer with one word: hello."));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(usage.Model, Is.EqualTo(offer.DefaultFastModel));
            Assert.That(usage.Cost, Is.GreaterThan(0).And.LessThan(0.01m));
            Assert.That(exception!.Refusal, Is.EqualTo(AiRefusal.CapReached));
        }
    }

    private static string Key()
    {
        return Environment.GetEnvironmentVariable("EVILCASE_AI_TEST_KEY") is { Length: > 0 } key
            ? key
            : throw new IgnoreException("EVILCASE_AI_TEST_KEY is not set.");
    }
}
