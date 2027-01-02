using System.Net;
using AngleSharp.Dom;
using Bunit;
using EvilBrains.EvilCase.Api.Client;
using EvilBrains.EvilCase.Api.Contract.Ai;
using EvilBrains.EvilCase.App.Components;
using EvilBrains.EvilCase.App.Layout;
using EvilBrains.EvilCase.App.Pages;
using EvilBrains.EvilCase.Domain.Ai;
using EvilBrains.EvilCase.Domain.Users;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;

namespace EvilBrains.EvilCase.Tests.Frontend;

public class AiAssistantSettingsRenderTests
{
    private const string Fast = "fast-model";

    private const string Strong = "strong-model";

    private const string ApiKey = "a-synthetic-api-key";

    private static readonly DateTime PeriodStart = new(2026, 12, 15, 13, 30, 0, DateTimeKind.Utc);

    private static readonly AiKeyInfo Key = new() { Hint = "k3Qx", Saved = PeriodStart };

    [Test]
    public async Task TheAiSectionRendersAsTheCurrentSection()
    {
        await using var ctx = Context(Client(Key), UserRole.Admin);
        ctx.Services.GetRequiredService<NavigationManager>().NavigateTo("/settings/ai-assistant");

        var component = ctx.Render<SettingsLayout>(static parameters => parameters.Add(
            static layout => layout.Body,
            static builder =>
            {
                builder.OpenComponent<AiAssistantSettings>(0);
                builder.CloseComponent();
            }));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(component.Find("[aria-current=page]").TextContent.Trim(), Is.EqualTo("AI asistent"), "the nav marks only the section shown");
            Assert.That(component.Find("#ai-cap").GetAttribute("value"), Is.EqualTo("50,00"));
        }
    }

    [Test]
    public async Task AUserOtherThanAnAdministratorOnlyReadsAndTests()
    {
        await using var ctx = Context(Client(Key), UserRole.User);
        var component = ctx.Render<AiAssistantSettings>();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(component.Find("fieldset").HasAttribute("disabled"), Is.True);
            Assert.That(Buttons(component), Has.None.AnyOf("Uložit nastavení", "Nahradit", "Smazat"));
            Assert.That(Button(component, "Vyzkoušet spojení").HasAttribute("disabled"), Is.False);
        }
    }

    [Test]
    public async Task WithoutAKeyNothingIsSwitchedOnOrTested()
    {
        await using var ctx = Context(Client(key: null), UserRole.Admin);
        var component = ctx.Render<AiAssistantSettings>();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(component.Find("#ai-enabled").HasAttribute("disabled"), Is.True);
            Assert.That(Button(component, "Vyzkoušet spojení").HasAttribute("disabled"), Is.True);
            Assert.That(component.FindAll("#ai-key"), Has.Count.EqualTo(1));
        }
    }

    [Test]
    public async Task ASavedKeyLeavesTheUnsavedSettingsInTheForm()
    {
        var client = Client(key: null);
        await using var ctx = Context(client, UserRole.Admin);
        var component = ctx.Render<AiAssistantSettings>();
        await component.Find("#ai-cap").ChangeAsync(new ChangeEventArgs { Value = "20" });
        client.GetAiSettings(Arg.Any<CancellationToken>()).Returns(Settings(Key));

        await SaveKey(component, $" {ApiKey} ");

        using (Assert.EnterMultipleScope())
        {
            await client.Received(1).SaveAiKey(Arg.Is<AiKeyEditRequest>(static request => request.ApiKey == ApiKey), Arg.Any<CancellationToken>());
            Assert.That(component.Find(".ec-ai-key-hint").TextContent, Does.EndWith(Key.Hint));
            Assert.That(component.FindAll("#ai-key"), Is.Empty, "the key does not stay in the page");
            Assert.That(component.Find("#ai-cap").GetAttribute("value"), Is.EqualTo("20"));
        }
    }

    [Test]
    public async Task ARejectedKeyIsReportedAtItsField()
    {
        var client = Client(key: null);
        client
            .SaveAiKey(Arg.Any<AiKeyEditRequest>(), Arg.Any<CancellationToken>())
            .Returns(static _ => Task.FromException(new ApiException(HttpStatusCode.UnprocessableEntity, responseBody: null)));
        await using var ctx = Context(client, UserRole.Admin);
        var component = ctx.Render<AiAssistantSettings>();

        await SaveKey(component, ApiKey);

        Assert.That(component.Find(".ec-field-error [role=alert]").TextContent, Is.EqualTo("Klíč neplatí. Poskytovatel ho odmítl."));
    }

    [Test]
    public async Task ADeletedKeySwitchesTheAssistantOff()
    {
        var client = Client(Key);
        await using var ctx = Context(client, UserRole.Admin);
        var component = ctx.Render<AiAssistantSettings>();
        client.GetAiSettings(Arg.Any<CancellationToken>()).Returns(Settings(key: null) with { IsEnabled = false });

        await Button(component, "Smazat").ClickAsync(new MouseEventArgs());
        await Button(component, "Smazat klíč").ClickAsync(new MouseEventArgs());

        using (Assert.EnterMultipleScope())
        {
            await client.Received(1).DeleteAiKey(Arg.Any<CancellationToken>());
            Assert.That(component.Find("#ai-enabled").HasAttribute("checked"), Is.False);
        }
    }

    [Test]
    public async Task TheSettingsAreSavedWithTheStartByPragueClocks()
    {
        var client = Client(Key);
        await using var ctx = Context(client, UserRole.Admin);
        var component = ctx.Render<AiAssistantSettings>();

        await component.Find("#ai-cap").ChangeAsync(new ChangeEventArgs { Value = "1 234,5" });
        await component.Find("#ai-period-day").ChangeAsync(new ChangeEventArgs { Value = "1. 7. 2026" });
        await component.Find("#ai-period-time").ChangeAsync(new ChangeEventArgs { Value = "8:15" });
        await SaveSettings(component);

        await client.Received(1).EditAiSettings(
            new AiSettingsEditRequest
            {
                IsEnabled = true,
                MonthlyCap = 1234.5m,
                PeriodStart = new DateTime(2026, 7, 1, 6, 15, 0, DateTimeKind.Utc),
                FastModel = Fast,
                StrongModel = Strong,
                TranscriptionModel = AiModelTier.Fast,
                IsScreeningEnabled = true,
            },
            Arg.Any<CancellationToken>());
        Assert.That(component.Find(".ec-ai-message").TextContent.Trim(), Is.EqualTo("Nastavení je uložené."));
    }

    [Test]
    public async Task SavingTheSettingsKeepsAKeyTypedButNotSaved()
    {
        await using var ctx = Context(Client(key: null), UserRole.Admin);
        var component = ctx.Render<AiAssistantSettings>();
        await component.Find("#ai-key").InputAsync(new ChangeEventArgs { Value = ApiKey });

        await SaveSettings(component);

        Assert.That(component.Find("#ai-key").GetAttribute("value"), Is.EqualTo(ApiKey), "the provider shows the key only once");
    }

    [TestCase("0", "Zapnutý AI asistent potřebuje strop nad nulou.")]
    [TestCase("100001", "Strop může být nejvýše 100 000 USD.")]
    [TestCase("padesát", "Zadejte částku, například 50 nebo 50,00.")]
    public async Task AWrongCapIsNotSent(string cap, string error)
    {
        var client = Client(Key);
        await using var ctx = Context(client, UserRole.Admin);
        var component = ctx.Render<AiAssistantSettings>();

        await component.Find("#ai-cap").ChangeAsync(new ChangeEventArgs { Value = cap });
        await SaveSettings(component);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(component.Find(".ec-field-error .validation-message:not([hidden])").TextContent, Is.EqualTo(error));
            await client.DidNotReceive().EditAiSettings(Arg.Any<AiSettingsEditRequest>(), Arg.Any<CancellationToken>());
        }
    }

    [Test]
    public async Task AModelTheApplicationLostStaysChosenAndIsNotSavedAgain()
    {
        var client = Client(Key);
        client.GetAiSettings(Arg.Any<CancellationToken>()).Returns(Settings(Key) with { StrongModel = "gone-model" });
        await using var ctx = Context(client, UserRole.Admin);
        var component = ctx.Render<AiAssistantSettings>();

        await SaveSettings(component);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(component.Find("#ai-strong-model").TextContent, Does.Contain("gone-model (už se nenabízí)"));
            Assert.That(
                component.Find(".ec-field-error .validation-message:not([hidden])").TextContent,
                Is.EqualTo("Tento model už aplikace nenabízí. Vyberte jiný."));
            await client.DidNotReceive().EditAiSettings(Arg.Any<AiSettingsEditRequest>(), Arg.Any<CancellationToken>());
        }
    }

    [Test]
    public async Task TheConnectionTestReportsTheKeyAndEveryModel()
    {
        var client = Client(Key);
        client.TestAiConnection(Arg.Any<CancellationToken>()).Returns(new AiConnectionTestResponse
        {
            FastModel = new AiModelCheck { IsAvailable = false },
            StrongModel = new AiModelCheck { IsAvailable = true, RetiresAt = new DateTime(2027, 6, 30, 12, 0, 0, DateTimeKind.Utc) },
        });
        await using var ctx = Context(client, UserRole.User);
        var component = ctx.Render<AiAssistantSettings>();

        await Button(component, "Vyzkoušet spojení").ClickAsync(new MouseEventArgs());

        Assert.That(Checks(component), Is.EqualTo(["Klíč platí", "Rychlý model není dostupný", "Silný model dostupný do 30. 6. 2027"]));
    }

    [TestCase(HttpStatusCode.UnprocessableEntity, "Klíč neplatí. Poskytovatel ho odmítl.")]
    [TestCase(HttpStatusCode.Conflict, "Klíč nejde přečíst. Správce ho musí vložit znovu.")]
    [TestCase(HttpStatusCode.BadGateway, "Poskytovatel neodpovídá. Zkuste to za chvíli znovu.")]
    public async Task AFailedConnectionTestSaysWhatFailed(HttpStatusCode status, string text)
    {
        var client = Client(Key);
        client
            .TestAiConnection(Arg.Any<CancellationToken>())
            .Returns(_ => Task.FromException<AiConnectionTestResponse>(new ApiException(status, responseBody: null)));
        await using var ctx = Context(client, UserRole.User);
        var component = ctx.Render<AiAssistantSettings>();

        await Button(component, "Vyzkoušet spojení").ClickAsync(new MouseEventArgs());

        Assert.That(Checks(component), Is.EqualTo([text]));
    }

    [Test]
    public async Task ChangedModelsAreSavedBeforeTheyAreTested()
    {
        await using var ctx = Context(Client(Key), UserRole.Admin);
        var component = ctx.Render<AiAssistantSettings>();

        await component.Find("#ai-fast-model").ClickAsync(new MouseEventArgs());
        await component.Find("[role=option][aria-selected=false]").ClickAsync(new MouseEventArgs());

        Assert.That(Button(component, "Vyzkoušet spojení").HasAttribute("disabled"), Is.True, "the test asks about the saved models");
    }

    [TestCase(AiCapState.Free, true, null)]
    [TestCase(AiCapState.Warning, true, "Spotřeba překročila 80 % měsíčního stropu. Při 100 % se AI asistent zastaví.")]
    [TestCase(AiCapState.Reached, true, "AI asistent je do 15. 1. 2027 14:30 zastavený.")]
    [TestCase(AiCapState.Reached, false, null)]
    public async Task TheSpendWarnsOnlyInTheCurrentPeriod(AiCapState state, bool isCurrent, string? text)
    {
        var client = Client(Key);
        client.GetAiUsage(Arg.Any<AiUsageRequest>(), Arg.Any<CancellationToken>()).Returns(Usage() with { CapState = state, IsCurrent = isCurrent });
        await using var ctx = Context(client, UserRole.User);

        var component = ctx.Render<AiUsageCard>();

        Assert.That(
            component.FindAll("[role=status]").Select(static status => status.TextContent.Trim()),
            text is null ? Is.Empty : Has.One.StartsWith(text));
    }

    [Test]
    public async Task TheSpendPagesToThePeriodBefore()
    {
        var client = Client(Key);
        await using var ctx = Context(client, UserRole.User);
        var component = ctx.Render<AiUsageCard>();

        Assert.That(component.Find("[aria-label='Další období']").HasAttribute("disabled"), Is.True, "nothing follows the current period");

        await component.Find("[aria-label='Předchozí období']").ClickAsync(new MouseEventArgs());

        await client.Received(1).GetAiUsage(new AiUsageRequest { Period = PeriodStart.AddTicks(-1) }, Arg.Any<CancellationToken>());
    }

    private static IAiClient Client(AiKeyInfo? key)
    {
        var client = Substitute.For<IAiClient>();
        client.GetAiSettings(Arg.Any<CancellationToken>()).Returns(Settings(key));
        client.GetAiUsage(Arg.Any<AiUsageRequest>(), Arg.Any<CancellationToken>()).Returns(Usage());

        return client;
    }

    private static AiSettingsResponse Settings(AiKeyInfo? key)
    {
        return new()
        {
            IsEnabled = key is not null,
            Provider = AiProvider.Anthropic,
            Key = key,
            MonthlyCap = 50,
            PeriodStart = PeriodStart,
            FastModel = Fast,
            StrongModel = Strong,
            TranscriptionModel = AiModelTier.Fast,
            IsScreeningEnabled = true,
            Models = [new() { ModelId = Fast, Name = "Fast" }, new() { ModelId = Strong, Name = "Strong" }],
        };
    }

    private static AiUsageResponse Usage()
    {
        return new()
        {
            From = PeriodStart,
            To = PeriodStart.AddMonths(1),
            IsCurrent = true,
            HasEarlier = true,
            MonthlyCap = 50,
            Spent = 41,
            CapState = AiCapState.Free,
            Items =
            [
                new() { Purpose = AiPurpose.FileTranscription, Model = "Fast", Calls = 3, InputTokens = 1200, OutputTokens = 300, Cost = 41 },
            ],
        };
    }

    private static BunitContext Context(IAiClient client, UserRole role)
    {
        var ctx = FrontendContext.Create();
        ctx.AddAuthorization().SetAuthorized("uzivatel@example.cz").SetRoles(role.ToString());
        ctx.Services.AddSingleton(client);

        return ctx;
    }

    private static async Task SaveKey(IRenderedComponent<AiAssistantSettings> component, string key)
    {
        await component.Find("#ai-key").InputAsync(new ChangeEventArgs { Value = key });
        await component.Find($"#{AiKeyField.FormId}").SubmitAsync();
    }

    private static async Task SaveSettings(IRenderedComponent<AiAssistantSettings> component)
    {
        await component.Find($"form:not(#{AiKeyField.FormId})").SubmitAsync();
    }

    private static IElement Button(IRenderedComponent<AiAssistantSettings> component, string text)
    {
        return component.FindAll("button").Single(button => string.Equals(button.TextContent.Trim(), text, StringComparison.Ordinal));
    }

    private static IEnumerable<string> Buttons(IRenderedComponent<AiAssistantSettings> component)
    {
        return component.FindAll("button").Select(static button => button.TextContent.Trim());
    }

    private static IEnumerable<string> Checks(IRenderedComponent<AiAssistantSettings> component)
    {
        return component.FindAll(".ec-ai-check").Select(static check => check.TextContent.Trim());
    }
}
