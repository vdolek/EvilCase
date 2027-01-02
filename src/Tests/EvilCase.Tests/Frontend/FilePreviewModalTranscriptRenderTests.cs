using System.Net;
using Bunit;
using EvilBrains.EvilCase.Api.Client;
using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.App.Components;
using EvilBrains.EvilCase.Domain.Files;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;

namespace EvilBrains.EvilCase.Tests.Frontend;

// The edit, the history and the compare of the text shown in the preview of its file.
public class FilePreviewModalTranscriptRenderTests
{
    private const string Blank = "<!-- page 1 -->\n\n<!-- page 2 -->";

    [Test]
    public async Task AnEditIsStoredAsTheNextVersionAndShowsIt()
    {
        await using var ctx = NewContext(out var markdown, out _, out var texts);
        var file = File("Plná moc.docx");
        var stored = Answer(texts, "První.");

        var component = await RenderText(ctx, file);
        await FilePreviewHeaderMenu.Select(component, "Upravit");
        var editing = Meta(component);
        markdown.Text = "Druhá.";
        await Dirty(component);
        await HeaderButton(component, "Uložit").ClickAsync(new MouseEventArgs());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(editing, Is.EqualTo("Upravujete verzi 1 přepisu"));
            Assert.That(stored, Is.EqualTo(["První.", "Druhá."]));
            await texts.Received(1).WriteFileText(file.FileId, 1, "", Arg.Any<FileTextWriteRequest>(), Arg.Any<CancellationToken>());
            Assert.That(component.FindAll(".ec-markdown-toolbar"), Is.Empty, "a save ends the edit");
            Assert.That(markdown.Opened[^1].Text, Is.EqualTo("Druhá."));
            Assert.That(component.FindAll(".ec-preview-actions [aria-label='Verze přepisu, 2']"), Has.Count.EqualTo(1));
        }
    }

    [Test]
    public async Task ARefusedEditStaysOpenAndSaysWhatTheTextBreaks()
    {
        await using var ctx = NewContext(out var markdown, out _, out var texts);
        Answer(texts, pdfPages: 2, "<!-- page 1 -->\n\nA.\n\n<!-- page 2 -->\n\nB.");
        texts
            .WriteFileText(Arg.Any<Guid>(), Arg.Any<int?>(), Arg.Any<string?>(), Arg.Any<FileTextWriteRequest>(), Arg.Any<CancellationToken>())
            .Returns(static _ => Task.FromException<FileTextVersionItem>(new ApiException(HttpStatusCode.BadRequest, responseBody: null)));

        var component = await RenderText(ctx, File("Výzva.pdf"));
        await FilePreviewHeaderMenu.Select(component, "Upravit");
        markdown.Text = "<!-- page 1 -->\n\nA.";
        await Dirty(component);
        await HeaderButton(component, "Uložit").ClickAsync(new MouseEventArgs());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(component.Find(".ec-preview-alert").TextContent, Does.Contain("od 1 do 2 popořadě"));
            Assert.That(component.FindAll(".ec-markdown-toolbar"), Has.Count.EqualTo(1));
        }
    }

    [Test]
    public async Task ATextOfAPdfThatIsNotThereIsWrittenUnderThePages()
    {
        await using var ctx = NewContext(out var markdown, out _, out var texts);
        var stored = Answer(texts, pdfPages: 2);

        var component = await RenderText(ctx, File("Výzva.pdf"));
        await component
            .FindAll(".ec-text-state-actions button")
            .Single(static button => string.Equals(button.TextContent.Trim(), "Napsat text", StringComparison.Ordinal))
            .ClickAsync(new MouseEventArgs());
        var (text, editable, _) = markdown.Opened[^1];
        markdown.Text = "<!-- page 1 -->\n\nA.\n\n<!-- page 2 -->";
        await Dirty(component);
        await HeaderButton(component, "Uložit").ClickAsync(new MouseEventArgs());

        using (Assert.EnterMultipleScope())
        {
            Assert.That((text.Trim(), editable), Is.EqualTo((Blank, true)));
            Assert.That(stored, Is.EqualTo([markdown.Text]));
            Assert.That(component.FindAll(".ec-text-source"), Has.Count.EqualTo(1), "the text written shows");
        }
    }

    [Test]
    public async Task AnOlderVersionOfTheTextReturnsAsTheNewest()
    {
        await using var ctx = NewContext(out var markdown, out _, out var texts);
        var file = File("Plná moc.docx");
        var stored = Answer(texts, "První.", "Druhá.");

        var component = await RenderText(ctx, file);
        await component.Find(".ec-preview-actions [aria-label='Verze přepisu, 2']").ClickAsync(new MouseEventArgs());
        await component.Find(".ec-preview-versions button").ClickAsync(new MouseEventArgs());
        await component.FindAll(".ec-preview-versions-option")[1].ClickAsync(new MouseEventArgs());
        var shown = markdown.Opened[^1].Text;
        var actions = await FilePreviewHeaderMenu.Texts(component);

        await component.FindAll(".ec-preview-versions-old button").Single(static button => button.TextContent.Contains("Vrátit se k této verzi", StringComparison.Ordinal)).ClickAsync(new MouseEventArgs());
        await component.Find(".ec-modal-footer .ec-button-primary").ClickAsync(new MouseEventArgs());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(shown, Is.EqualTo("První."));
            Assert.That(actions, Does.Not.Contain("Upravit"), "only the current version is edited");
            Assert.That(stored, Is.EqualTo(["První.", "Druhá.", "První."]));
            Assert.That(component.FindAll(".ec-preview-versions-old"), Is.Empty);
            Assert.That(component.FindAll(".ec-preview-actions [aria-label='Verze přepisu, 3']"), Has.Count.EqualTo(1));
        }
    }

    [Test]
    public async Task PorovnatOnTheTextComparesItsVersions()
    {
        await using var ctx = NewContext(out _, out var compares, out var texts);
        Answer(texts, "První.", "Druhá.");

        var component = await RenderText(ctx, File("Plná moc.docx"));
        await component.Find(".ec-preview-actions [aria-label='Porovnat']").ClickAsync(new MouseEventArgs());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Meta(component), Is.EqualTo("Porovnání verze 1 přepisu s verzí 2"));
            Assert.That(compares.MarkdownOpened, Is.EqualTo([("První.", "Druhá.")]));
        }
    }

    [Test]
    public async Task VersionsThatDidNotLoadAreAskedForAgainFromTheCompare()
    {
        await using var ctx = NewContext(out _, out var compares, out var texts);
        Answer(texts, "První.", "Druhá.");
        var versions = await texts.ListFileTextVersions(Guid.Empty, version: null, part: null, CancellationToken.None);
        texts
            .ListFileTextVersions(Arg.Any<Guid>(), Arg.Any<int?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(static _ => Task.FromException<FileTextVersionListResponse>(new HttpRequestException()), _ => Task.FromResult(versions));

        var component = await RenderText(ctx, File("Plná moc.docx"));
        await component.Find(".ec-preview-actions [aria-label='Porovnat']").ClickAsync(new MouseEventArgs());
        await component.Find(".ec-text-compare-state button").ClickAsync(new MouseEventArgs());

        Assert.That(compares.MarkdownOpened, Is.EqualTo([("První.", "Druhá.")]));
    }

    [Test]
    public async Task ANewVersionOfTheFileEndsTheCompareOfItsText()
    {
        await using var ctx = NewContext(out _, out _, out var texts);
        var file = File("Plná moc.docx");
        Answer(texts, "První.", "Druhá.");

        var component = await RenderText(ctx, file);
        await component.Find(".ec-preview-actions [aria-label='Porovnat']").ClickAsync(new MouseEventArgs());
        component.Render(parameters => parameters.Add(static modal => modal.Files, [file with { Version = 2, VersionCount = 2 }]));

        Assert.That(component.FindAll(".ec-text-source"), Has.Count.EqualTo(1), "the text of the new version shows");
    }

    [Test]
    public async Task TheTextOfAnOlderVersionOfTheFileHasAHistoryButNoEdit()
    {
        await using var ctx = NewContext(out _, out _, out var texts);
        var file = File("Plná moc.docx") with { Version = 2, VersionCount = 2 };
        Answer(texts, "První.", "Druhá.");

        var component = await RenderText(ctx, file, version: 1);
        var actions = await FilePreviewHeaderMenu.Texts(component);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(component.FindAll(".ec-preview-actions [aria-label='Verze přepisu, 2']"), Has.Count.EqualTo(1));
            Assert.That(actions, Does.Not.Contain("Upravit"));
        }
    }

    // Answers as the server does over the wordings it returns, oldest first.
    private static List<string> Answer(IFileTextsClient texts, params string[] wordings)
    {
        return Answer(texts, pdfPages: null, wordings);
    }

    private static List<string> Answer(IFileTextsClient texts, int? pdfPages, params string[] wordings)
    {
        var stored = wordings.ToList();

        texts
            .ReadFileText(Arg.Any<Guid>(), Arg.Any<int?>(), Arg.Any<string?>(), Arg.Any<int?>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(call => Read(call.ArgAt<int?>(3) ?? stored.Count));
        texts
            .ListFileTextVersions(Arg.Any<Guid>(), Arg.Any<int?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(_ => new FileTextVersionListResponse { Items = [.. Enumerable.Range(1, stored.Count).Reverse().Select(number => Read(number).TextVersion!)] });
        texts
            .WriteFileText(Arg.Any<Guid>(), Arg.Any<int?>(), Arg.Any<string?>(), Arg.Any<FileTextWriteRequest>(), Arg.Any<CancellationToken>())
            .Returns(call => Store(call.Arg<FileTextWriteRequest>().Text));
        texts
            .RestoreFileText(Arg.Any<Guid>(), Arg.Any<int>(), Arg.Any<int?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(call => Store(stored[call.ArgAt<int>(1) - 1]));

        return stored;

        FileTextPage Read(int number)
        {
            return number == 0
                ? FileTextPages.State(FileTextState.NotTranscribed, FileTextReason.AiDisabled, pdfPages)
                : FileTextPages.Text(stored[number - 1], number) with { PdfPageCount = pdfPages };
        }

        FileTextVersionItem Store(string text)
        {
            stored.Add(text);

            return Read(stored.Count).TextVersion!;
        }
    }

    private static async Task Dirty(IRenderedComponent<FilePreviewModal> component)
    {
        await component.InvokeAsync(async () => await component.FindComponent<MarkdownView>().Instance.NotifyChanged(dirty: true, [], []));
    }

    private static string Meta(IRenderedComponent<FilePreviewModal> component)
    {
        return string.Join(' ', component.Find(".ec-preview-meta").TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }

    private static AngleSharp.Dom.IElement HeaderButton(IRenderedComponent<FilePreviewModal> component, string text)
    {
        return component
            .FindAll(".ec-modal-large .ec-modal-header button")
            .Single(button => string.Equals(button.TextContent.Trim(), text, StringComparison.Ordinal));
    }

    private static BunitContext NewContext(out StubMarkdownEditors markdown, out StubTextCompares compares, out IFileTextsClient texts)
    {
        var ctx = FrontendContext.Create();
        ctx.Services.AddSingleton(Substitute.For<IFileSignaturesClient>());
        markdown = ctx.Services.GetRequiredService<StubMarkdownEditors>();
        compares = ctx.Services.GetRequiredService<StubTextCompares>();
        texts = ctx.Services.GetRequiredService<IFileTextsClient>();

        return ctx;
    }

    private static async Task<IRenderedComponent<FilePreviewModal>> RenderText(BunitContext ctx, FileListItem file, int? version = null)
    {
        var component = ctx.Render<FilePreviewModal>(parameters => parameters
            .Add(static modal => modal.Files, [file])
            .Add(static modal => modal.FileId, file.FileId)
            .Add(static modal => modal.Version, version)
            .Add(static modal => modal.LoadContent, static (_, _, _) => Task.FromResult<Stream>(new MemoryStream("%PDF"u8.ToArray())))
            .Add(static modal => modal.LoadVersions, static (_, _) => Task.FromResult<IReadOnlyList<FileVersionItem>>([]))
            .Add(static modal => modal.UploadVersion, static (_, _) => Task.FromResult<(string?, string?)>((null, null)))
            .Add(static modal => modal.Rename, static (_, _, _) => Task.CompletedTask)
            .Add(static modal => modal.Open, value: true));

        await component.FindAll(".ec-preview-switch button")[1].ClickAsync(new MouseEventArgs());

        return component;
    }

    private static FileListItem File(string name)
    {
        return new FileListItem
        {
            FileId = Guid.NewGuid(),
            FileName = name,
            SizeBytes = 4096,
            Created = new DateTime(2026, 3, 2, 10, 0, 0, DateTimeKind.Utc),
            Version = 1,
            VersionCount = 1,
        };
    }
}
