using EvilBrains.EvilCase.Ai;
using EvilBrains.EvilCase.Api.Contract.Ai;
using EvilBrains.EvilCase.Business.Ai;
using EvilBrains.EvilCase.Domain.Ai;
using EvilBrains.EvilCase.Tests.Auth;
using EvilBrains.EvilCase.Tests.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Npgsql;

namespace EvilBrains.EvilCase.Tests.Ai;

/// <summary>
/// The database stamps the time of a call, so the tests move the clock of the application instead.
/// </summary>
public class AiServiceTests : TenantFixture
{
    private const string Key = "synthetic-provider-key";

    // The model below costs 1 USD per million tokens of input and 5 of output: one call is 2 USD.
    private static readonly AiTokens CallTokens = new() { Input = 900_000, CacheRead = 1_000_000, CacheWrite = 0, Output = 200_000 };

    private TestTimeProvider time = null!;

    private IAiGateway gateway = null!;

    private ScriptedChatClient model = null!;

    private TestAiServices services = null!;

    protected override bool AsHost => true;

    [SetUp]
    public void SetUpService()
    {
        this.time = new(DateTime.UtcNow);

        this.model = new(ScriptedChatClient.Text("answer"));

        this.gateway = Substitute.For<IAiGateway>();
        this.gateway.GetOffer(Arg.Any<AiProvider>()).Returns(TestAiOffer.Create());
        this.gateway.CreateChatClient(AiProvider.Anthropic, Key, Arg.Any<string>()).Returns(this.model);
        this.gateway.ReadTokens(AiProvider.Anthropic, Arg.Any<UsageDetails>()).Returns(CallTokens);

        this.services = new(this.gateway, this.time);
    }

    [TearDown]
    public async Task TearDownService()
    {
        this.model.Dispose();
        await this.services.DisposeAsync();
    }

    [Test]
    public async Task ACallIsRecordedWithItsPriceUnderItsUser()
    {
        await this.SwitchOn();

        await this.Call(this.Tenant, AiModelTier.Strong);

        var usage = await this.Tenant.Context.AiUsages.SingleAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(usage.UserId, Is.EqualTo(this.Tenant.UserId));
            Assert.That((usage.Purpose, usage.Provider, usage.Model), Is.EqualTo((AiPurpose.FileTranscription, AiProvider.Anthropic, TestAiOffer.Strong)));
            Assert.That((usage.InputTokens, usage.CacheReadTokens, usage.CacheWriteTokens, usage.OutputTokens), Is.EqualTo((900_000L, 1_000_000L, 0L, 200_000L)));
            Assert.That(usage.Cost, Is.EqualTo(2));
        }
    }

    [Test]
    public async Task NoCallIsMadeOverTheCap()
    {
        await this.SwitchOn(cap: 4);

        using var client = await this.services.CreateClient(this.Tenant);

        await client.GetResponseAsync("first");
        await client.GetResponseAsync("second");
        var exception = await Assert.ThrowsAsync<AiRefusedException>(async () => await client.GetResponseAsync("third"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(exception!.Refusal, Is.EqualTo(AiRefusal.CapReached));
            Assert.That(this.model.Requests, Has.Count.EqualTo(2));
            Assert.That(await this.Tenant.Context.AiUsages.CountAsync(), Is.EqualTo(2));
        }
    }

    [Test]
    public async Task TheNextPeriodStartsFromZero()
    {
        await this.SwitchOn(cap: 2);
        await this.Call(this.Tenant);

        this.time.Advance(TimeSpan.FromDays(32));
        await this.Call(this.Tenant);

        Assert.That(this.model.Requests, Has.Count.EqualTo(2));
    }

    [Test]
    public async Task ASpendIsCountedAgainFromAMovedStart()
    {
        await this.SwitchOn(cap: 2);
        await this.Call(this.Tenant);

        await this.Tenant.Context.TenantAiSettings.ExecuteUpdateAsync(setters =>
            setters.SetProperty(static row => row.PeriodStart, this.time.UtcNow.AddMinutes(5)));
        var before = await this.Refusal(this.Tenant);

        this.time.Advance(TimeSpan.FromMinutes(6));
        await this.Call(this.Tenant);

        Assert.That(before, Is.EqualTo(AiRefusal.CapReached), "the spend belongs to the period before the start");
    }

    [Test]
    public async Task AnotherTenantSpendsItsOwnCap()
    {
        await this.SwitchOn(cap: 2);
        await this.Call(this.Tenant);

        await using var other = await TestTenant.Create(asHost: true);
        await this.services.SwitchOn(other, Key, cap: 2, TestAiOffer.Fast, TestAiOffer.Strong);
        await this.Call(other);

        var usage = await this.ReadUsage(other);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(this.model.Requests, Has.Count.EqualTo(2));
            Assert.That(usage.Spent, Is.EqualTo(2), "the spend of another tenant is neither counted nor shown");
        }
    }

    [Test]
    public async Task AnAssistantSwitchedOffStopsAClientAlreadyCreated()
    {
        await this.SwitchOn();
        using var client = await this.services.CreateClient(this.Tenant);

        await this.Tenant.Context.TenantAiSettings.ExecuteUpdateAsync(static setters => setters.SetProperty(static row => row.IsEnabled, valueExpression: false));
        var exception = await Assert.ThrowsAsync<AiRefusedException>(async () => await client.GetResponseAsync("question"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(exception!.Refusal, Is.EqualTo(AiRefusal.Disabled));
            Assert.That(this.model.Requests, Is.Empty);
        }
    }

    [Test]
    public async Task ATenantThatCannotCallGetsNoClient()
    {
        var withoutSettings = await this.Refusal(this.Tenant);

        await this.SwitchOn(fastModel: "retired");
        var withoutPrice = await this.Refusal(this.Tenant);

        await this.Tenant.Context.TenantAiSettings.ExecuteUpdateAsync(static setters => setters.SetProperty(static row => row.FastModel, TestAiOffer.Fast));
        await this.Tenant.Context.TenantAiKeys.ExecuteDeleteAsync();
        var withoutKey = await this.Refusal(this.Tenant);

        Assert.That(
            (withoutSettings, withoutPrice, withoutKey),
            Is.EqualTo((AiRefusal.Disabled, AiRefusal.ModelNotOffered, AiRefusal.KeyMissing)));
    }

    [TestCase(AiProviderFailure.SpendLimitReached, AiProviderStop.SpendLimitReached)]
    [TestCase(AiProviderFailure.KeyRejected, AiProviderStop.KeyRejected)]
    [TestCase(AiProviderFailure.Unavailable, null)]
    public async Task AProviderThatRefusesEveryCallIsShownUntilACallPasses(AiProviderFailure failure, AiProviderStop? stop)
    {
        await this.SwitchOn();
        using var failing = new ScriptedChatClient(ScriptedChatClient.Failure(new AiProviderException(failure, new InvalidOperationException())), ScriptedChatClient.Text("answer"));
        this.gateway.CreateChatClient(AiProvider.Anthropic, Key, Arg.Any<string>()).Returns(failing);

        await Assert.ThrowsAsync<AiProviderException>(async () => await this.Call(this.Tenant));
        var stopped = await this.ReadStop();
        await this.Call(this.Tenant);

        Assert.That((stopped, await this.ReadStop()), Is.EqualTo((stop, (AiProviderStop?)null)));
    }

    [Test]
    public async Task EveryAnswerIsLimitedAndComesFromThePricedModel()
    {
        await this.SwitchOn();
        using var client = await this.services.CreateClient(this.Tenant);

        await client.GetResponseAsync("question", new ChatOptions { ModelId = TestAiOffer.Other });
        await client.GetResponseAsync("question", new ChatOptions { MaxOutputTokens = 100 });

        var options = this.model.Requests.Select(static request => (request.Options!.ModelId, request.Options.MaxOutputTokens));

        Assert.That(
            options,
            Is.EqualTo(((string?, int?)[])[(TestAiOffer.Fast, MeteredChatClient.DefaultMaxOutputTokens), (TestAiOffer.Fast, 100)]));
    }

    [Test]
    public async Task ACallStaysRecordedWhenTheFeatureRollsBack()
    {
        await this.SwitchOn();

        await using (await this.Tenant.Context.Database.BeginTransactionAsync())
            await this.Call(this.Tenant);

        Assert.That(await this.Tenant.Context.AiUsages.CountAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task ARecordedCallCannotBeChangedOrDeleted()
    {
        await this.SwitchOn();
        await this.Call(this.Tenant);

        var update = await Assert.ThrowsAsync<PostgresException>(async () =>
            await this.Tenant.Context.AiUsages.ExecuteUpdateAsync(static setters => setters.SetProperty(static row => row.Cost, 0)));
        var delete = await Assert.ThrowsAsync<PostgresException>(async () => await this.Tenant.Context.AiUsages.ExecuteDeleteAsync());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(update!.MessageText, Is.EqualTo("public.AiUsages is append only"));
            Assert.That(delete!.MessageText, Is.EqualTo("public.AiUsages is append only"));
        }
    }

    [Test]
    public async Task TheOverviewSumsThePeriodByPurposeAndModel()
    {
        await this.SwitchOn(cap: 7);
        await this.Call(this.Tenant, AiModelTier.Strong);
        await this.Call(this.Tenant, AiModelTier.Fast);
        await this.Call(this.Tenant, AiModelTier.Fast);

        var usage = await this.ReadUsage(this.Tenant);

        using (Assert.EnterMultipleScope())
        {
            Assert.That((usage.Spent, usage.MonthlyCap, usage.CapState), Is.EqualTo((6m, 7m, AiCapState.Warning)));
            Assert.That((usage.IsCurrent, usage.HasEarlier), Is.EqualTo((true, false)));
            Assert.That(usage.Items, Is.EqualTo([Item("Fast", calls: 2), Item("Strong", calls: 1)]));
        }
    }

    [Test]
    public async Task TheOverviewReachesAnEarlierPeriod()
    {
        await this.SwitchOn();
        await this.Call(this.Tenant);

        this.time.Advance(TimeSpan.FromDays(32));
        var current = await this.ReadUsage(this.Tenant);
        var earlier = await this.ReadUsage(this.Tenant, current.From.AddTicks(-1));

        using (Assert.EnterMultipleScope())
        {
            Assert.That((current.Spent, current.IsCurrent, current.HasEarlier), Is.EqualTo((0m, true, true)));
            Assert.That((earlier.Spent, earlier.IsCurrent, earlier.HasEarlier), Is.EqualTo((2m, false, false)));
            Assert.That(earlier.To, Is.EqualTo(current.From));
        }
    }

    private static AiUsageItem Item(string model, int calls)
    {
        return new()
        {
            Purpose = AiPurpose.FileTranscription,
            Model = model,
            Calls = calls,
            InputTokens = 1_900_000 * calls,
            OutputTokens = 200_000 * calls,
            Cost = 2 * calls,
        };
    }

    private async Task SwitchOn(decimal cap = 50, string fastModel = TestAiOffer.Fast)
    {
        await this.services.SwitchOn(this.Tenant, Key, cap, fastModel, TestAiOffer.Strong);
    }

    private async Task Call(TestTenant tenant, AiModelTier tier = AiModelTier.Fast)
    {
        using var client = await this.services.CreateClient(tenant, tier);

        await client.GetResponseAsync("question");
    }

    private async Task<AiRefusal> Refusal(TestTenant tenant)
    {
        var exception = await Assert.ThrowsAsync<AiRefusedException>(async () => await this.Call(tenant));

        return exception!.Refusal;
    }

    private async Task<AiProviderStop?> ReadStop()
    {
        return (await new AiSettingsReader(this.Tenant.Session, this.gateway, this.time).ReadSettings(CancellationToken.None)).ProviderStop;
    }

    private async Task<AiUsageResponse> ReadUsage(TestTenant tenant, DateTime? period = null)
    {
        return await new AiUsageReader(tenant.Session, this.gateway, this.time).ReadUsage(new() { Period = period }, CancellationToken.None);
    }
}
