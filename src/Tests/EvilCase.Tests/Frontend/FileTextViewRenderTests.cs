using System.Net;
using Bunit;
using EvilBrains.EvilCase.Api.Client;
using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.App.Components;
using EvilBrains.EvilCase.App.Components.Ec;
using EvilBrains.EvilCase.App.Files;
using EvilBrains.EvilCase.App.Icons;
using EvilBrains.EvilCase.Domain.Ai;
using EvilBrains.EvilCase.Domain.Files;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute.ExceptionExtensions;

namespace EvilBrains.EvilCase.Tests.Frontend;

public class FileTextViewRenderTests
{
    private static readonly EcMenuItem[] Actions = [new() { Text = "Přepsat text", Icon = AppIcons.Refresh, OnSelect = EventCallback.Empty }];

    [Test]
    public void ALongTextIsReadWholeFromItsPagesOfOneWording()
    {
        using var ctx = FrontendContext.Create();
        var texts = ctx.Services.GetRequiredService<IFileTextsClient>();

        Answer(texts, FileTextPages.Text("# Výz", textVersion: 3) with { PageCount = 2 });
        texts
            .ReadFileText(Arg.Any<Guid>(), 1, "", 3, 2, Arg.Any<CancellationToken>())
            .Returns(FileTextPages.Text("va\n\n[nečitelné]", textVersion: 3) with { Page = 2, PageCount = 2 });

        var component = Render(ctx);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(ctx.Services.GetRequiredService<StubMarkdownEditors>().Opened.Select(static opened => opened.Text), Is.EqualTo(["# Výzva\n\n[nečitelné]"]));
            Assert.That(component.Find(".ec-text-source-origin").TextContent, Does.StartWith("Přepsáno modelem · Claude Opus 5.6 · "));
            Assert.That(component.Find(".ec-alert-warning").TextContent, Is.EqualTo("V přepisu je 1 nečitelné místo."));
        }
    }

    [Test]
    public async Task ATextBeingMadeShowsByItselfOnceItIsThere()
    {
        await using var ctx = FrontendContext.Create();
        var texts = ctx.Services.GetRequiredService<IFileTextsClient>();
        var made = new TaskCompletionSource();

        texts
            .ReadFileText(Arg.Any<Guid>(), Arg.Any<int?>(), Arg.Any<string?>(), Arg.Any<int?>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(
                static _ => Task.FromResult(FileTextPages.State(FileTextState.Pending)),
                static _ => Task.FromException<FileTextPage>(new ApiException(HttpStatusCode.InternalServerError, responseBody: null)),
                static _ => Task.FromResult(FileTextPages.Text("Text.")));

        var component = Render(
            ctx,
            parameters => parameters
                .Add(static view => view.PollInterval, TimeSpan.FromMilliseconds(1))
                .Add(static view => view.OnMade, made.SetResult));

        await made.Task.WaitAsync(TimeSpan.FromSeconds(10));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(component.FindAll(".ec-preview-message"), Is.Empty);
            Assert.That(ctx.Services.GetRequiredService<StubMarkdownEditors>().Opened.Select(static opened => opened.Text), Is.EqualTo(["Text."]), "a failed question is asked again");
        }
    }

    [Test]
    public async Task TheFlagShowsOnceTheCheckOfTheTextEnds()
    {
        await using var ctx = FrontendContext.Create();
        var made = new TaskCompletionSource();

        ctx.Services
            .GetRequiredService<IFileTextsClient>()
            .ReadFileText(Arg.Any<Guid>(), Arg.Any<int?>(), Arg.Any<string?>(), Arg.Any<int?>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(
                static _ => Task.FromResult(FileTextPages.Text("Text.", checkPending: true)),
                static _ => Task.FromResult(FileTextPages.Text("Text.", flag: "Důvod.")));

        var component = Render(
            ctx,
            parameters => parameters
                .Add(static view => view.PollInterval, TimeSpan.FromMilliseconds(1))
                .Add(static view => view.OnMade, made.SetResult));

        await made.Task.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.That(component.Find(".ec-text-flag").TextContent, Does.Contain("Důvod."));
    }

    [Test]
    public async Task AnEditKeepsTheTextItBeganWithWhenANewerComes()
    {
        await using var ctx = FrontendContext.Create();
        var asked = new TaskCompletionSource();
        var newer = new TaskCompletionSource<FileTextPage>();

        ctx.Services
            .GetRequiredService<IFileTextsClient>()
            .ReadFileText(Arg.Any<Guid>(), Arg.Any<int?>(), Arg.Any<string?>(), Arg.Any<int?>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(
                static _ => Task.FromResult(FileTextPages.Text("Text.") with { State = FileTextState.Pending }),
                async _ =>
                {
                    asked.SetResult();

                    return await newer.Task;
                });

        var component = Render(ctx, static parameters => parameters.Add(static view => view.PollInterval, TimeSpan.FromMilliseconds(1)));
        await asked.Task.WaitAsync(TimeSpan.FromSeconds(10));
        component.Render(static parameters => parameters.Add(static view => view.Edit, new MarkdownEdit(Locked: false, Changes: null, Notes: null, default, default, default, default)));
        await component.InvokeAsync(() => newer.SetResult(FileTextPages.Text("Novější.", textVersion: 2)));

        Assert.That(ctx.Services.GetRequiredService<StubMarkdownEditors>().Opened.Select(static opened => opened.Text), Is.EqualTo(["Text."]));
    }

    [Test]
    public async Task AFailedQuestionAfterARequestIsAskedAgain()
    {
        await using var ctx = FrontendContext.Create();
        var made = new TaskCompletionSource();

        ctx.Services
            .GetRequiredService<IFileTextsClient>()
            .ReadFileText(Arg.Any<Guid>(), Arg.Any<int?>(), Arg.Any<string?>(), Arg.Any<int?>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(
                static _ => Task.FromResult(FileTextPages.State(FileTextState.NotTranscribed)),
                static _ => Task.FromException<FileTextPage>(new ApiException(HttpStatusCode.InternalServerError, responseBody: null)),
                static _ => Task.FromResult(FileTextPages.Text("Text.")));

        var component = Render(
            ctx,
            parameters => parameters
                .Add(static view => view.PollInterval, TimeSpan.FromMilliseconds(1))
                .Add(static view => view.OnMade, made.SetResult));
        await component.InvokeAsync(component.Instance.Reload);

        await made.Task.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.That(component.FindAll(".ec-preview-message"), Is.Empty);
    }

    [TestCase(FileTextState.NotTranscribed, FileTextReason.LongPdf, "Nepřepsáno", "PDF má 120 stran, přepis spusťte ručně.", true)]
    [TestCase(FileTextState.NotTranscribed, FileTextReason.AiDisabled, "Nepřepsáno", "AI asistent je vypnutý.", true)]
    [TestCase(FileTextState.Unreadable, FileTextReason.Damaged, "Text nelze přečíst", "Soubor je poškozený nebo chráněný heslem.", true)]
    [TestCase(FileTextState.NoText, null, "Soubor nemá text", "Tento formát text nenese, nebo je dokument prázdný.", false)]
    public void AMissingTextSaysWhyAndOffersToMakeIt(FileTextState state, FileTextReason? reason, string title, string text, bool offered)
    {
        using var ctx = FrontendContext.Create();
        Answer(ctx.Services.GetRequiredService<IFileTextsClient>(), FileTextPages.State(state, reason, pdfPages: 120));

        var component = Render(ctx, static parameters => parameters.Add(static view => view.Actions, Actions));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(component.Find(".ec-preview-message-title").TextContent, Is.EqualTo(title));
            Assert.That(component.Find(".ec-preview-message-text").TextContent, Is.EqualTo(text));
            Assert.That(component.FindAll(".ec-text-state-actions button"), Has.Count.EqualTo(offered ? 1 : 0));
        }
    }

    [TestCase("Výzva.pdf", true)]
    [TestCase("Zpráva.eml", false)]
    public void AFileFromBeforeTextsWereStoredTakesAWrittenTextUnlessItCarriesOthers(string name, bool offered)
    {
        using var ctx = FrontendContext.Create();
        Answer(ctx.Services.GetRequiredService<IFileTextsClient>(), FileTextPages.State(FileTextState.NotTranscribed, FileTextReason.UploadedEarlier));

        var component = Render(ctx, static parameters => parameters.Add(static view => view.OnWrite, static () => { }), name);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(component.FindAll(".ec-text-state-actions button"), Has.Count.EqualTo(offered ? 1 : 0));
            Assert.That(component.Instance.Editable is not null, Is.EqualTo(offered));
        }
    }

    [Test]
    public void ATextWhoseNewRunFailedStaysWithTheReason()
    {
        using var ctx = FrontendContext.Create();
        Answer(ctx.Services.GetRequiredService<IFileTextsClient>(), FileTextPages.Text("Text.") with { Reason = FileTextReason.ModelUnavailable });

        var component = Render(ctx);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(component.Find(".ec-alert-warning").TextContent, Does.Contain("ukazuje se dosavadní").And.Contain("Model není dostupný."));
            Assert.That(ctx.Services.GetRequiredService<StubMarkdownEditors>().Opened, Has.Count.EqualTo(1));
        }
    }

    [TestCase(HttpStatusCode.NotFound, "Text není k dispozici")]
    [TestCase(HttpStatusCode.InternalServerError, "Text se nepodařilo načíst. Zkuste to za chvíli znovu.")]
    public void AnAnswerWithoutATextShowsAMessage(HttpStatusCode status, string message)
    {
        using var ctx = FrontendContext.Create();
        ctx.Services
            .GetRequiredService<IFileTextsClient>()
            .ReadFileText(Arg.Any<Guid>(), Arg.Any<int?>(), Arg.Any<string?>(), Arg.Any<int?>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new ApiException(status, responseBody: null));

        Assert.That(Render(ctx).Find(".ec-preview-message").TextContent, Does.Contain(message));
    }

    [Test]
    public async Task TheButtonOfAPageOffersBothModelsForThatPage()
    {
        await using var ctx = FrontendContext.Create();
        Answer(ctx.Services.GetRequiredService<IFileTextsClient>(), FileTextPages.Text("<!-- page 2 -->\n\nText."));
        var asked = new List<(int, AiModelTier)>();

        var component = Render(ctx, parameters => parameters.Add(static view => view.OnRequestPage, asked.Add));

        await component.InvokeAsync(async () => await component.FindComponent<MarkdownView>().Instance.NotifyPage(2, 40, 120, bottom: null));
        var items = component.FindAll("[role=menuitem]").Select(static item => item.TextContent.Trim()).ToArray();
        await component.FindAll("[role=menuitem]")[1].ClickAsync(new());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(items, Is.EqualTo(["Přepsat stranu silným modelem", "Přepsat stranu rychlým modelem"]));
            Assert.That(asked, Is.EqualTo([(2, AiModelTier.Fast)]));
            Assert.That(component.FindAll("[role=menuitem]"), Is.Empty);
        }
    }

    private static void Answer(IFileTextsClient texts, FileTextPage page)
    {
        texts
            .ReadFileText(Arg.Any<Guid>(), Arg.Any<int?>(), Arg.Any<string?>(), Arg.Is<int?>(static number => number == null), 1, Arg.Any<CancellationToken>())
            .Returns(page);
    }

    private static IRenderedComponent<FileTextView> Render(BunitContext ctx, Action<ComponentParameterCollectionBuilder<FileTextView>>? more = null, string fileName = "Výzva.pdf")
    {
        return ctx.Render<FileTextView>(parameters =>
        {
            parameters
                .Add(static view => view.FileId, Guid.NewGuid())
                .Add(static view => view.Version, 1)
                .Add(static view => view.Part, "")
                .Add(static view => view.FileName, fileName);

            more?.Invoke(parameters);
        });
    }
}
