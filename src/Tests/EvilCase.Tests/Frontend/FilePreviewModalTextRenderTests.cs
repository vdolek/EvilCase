using System.Net;
using System.Text;
using Bunit;
using EvilBrains.EvilCase.Api.Client;
using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.App.Components;
using EvilBrains.EvilCase.Domain.Ai;
using EvilBrains.EvilCase.Domain.Files;
using EvilBrains.EvilCase.Tests.Files.Signatures;
using EvilBrains.EvilCase.Tests.Formats;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;

namespace EvilBrains.EvilCase.Tests.Frontend;

public class FilePreviewModalTextRenderTests
{
    private const string Email = "From: jan@vzorov.example\r\nSubject: Podklady\r\nMIME-Version: 1.0\r\nContent-Type: multipart/mixed; boundary=b\r\n\r\n"
        + "--b\r\nContent-Type: text/plain\r\n\r\nzdravim\r\n--b\r\nContent-Type: text/plain\r\nContent-Disposition: attachment; filename=priloha.txt\r\n\r\npokyn\r\n--b--\r\n";

    private const string AttachmentMenu = "[aria-label='Další akce s přílohou']";

    [TestCase("Výzva.pdf", true)]
    [TestCase("Plná moc.docx", true)]
    [TestCase("Rozhodnutí.pdf.p7m", true)]
    [TestCase("Poznámky.txt", false)]
    [TestCase("Poznámky.md", false)]
    [TestCase("Záznam.mp3", false)]
    public void OnlyAFileWhoseTextIsNotItsContentSwitchesToIt(string name, bool switches)
    {
        using var ctx = NewContext();

        var component = Render(ctx, File(name));

        Assert.That(component.FindAll(".ec-preview-switch").Count > 0, Is.EqualTo(switches));
    }

    [Test]
    public async Task TheTextHoldsOverTheStepToAnotherFile()
    {
        await using var ctx = NewContext();
        var files = new FileListItem[] { File("Výzva.pdf"), File("Obálka.jpg") };
        var texts = ctx.Services.GetRequiredService<IFileTextsClient>();
        Answer(texts, FileTextPages.Text("Text."));

        var component = Render(ctx, files);
        await ShowText(component);
        component.Render(parameters => parameters.Add(static modal => modal.FileId, files[1].FileId));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(component.FindAll(".ec-text-source"), Has.Count.EqualTo(1));
            await texts.Received(1).ReadFileText(files[1].FileId, 1, "", Arg.Is<int?>(static number => number == null), 1, Arg.Any<CancellationToken>());
        }
    }

    [Test]
    public async Task ThePreviewOpensWithoutWaitingForTheTextsAndStaysOnceTheyArrive()
    {
        await using var ctx = NewContext();
        var file = File("Obálka.jpg");
        var held = new TaskCompletionSource<FileTextListResponse>();
        ctx
            .Services
            .GetRequiredService<IFileTextsClient>()
            .ListFileTexts(Arg.Any<Guid>(), Arg.Any<int?>(), Arg.Any<CancellationToken>())
            .Returns(held.Task);

        var component = Render(ctx, file);
        var preview = component.FindComponent<ImagePreview>().Instance;
        await component.InvokeAsync(() => held.SetResult(new FileTextListResponse { Version = 1, IsUnpacked = true, Items = [] }));

        Assert.That(component.FindComponent<ImagePreview>().Instance, Is.SameAs(preview));
    }

    [TestCase("Přepsat text silným modelem", AiModelTier.Strong)]
    [TestCase("Přepsat text rychlým modelem", AiModelTier.Fast)]
    public async Task APdfAlwaysOffersBothModelsAndTheViewFollowsTheRequest(string action, AiModelTier tier)
    {
        await using var ctx = NewContext();
        var file = File("Výzva.pdf");
        var texts = ctx.Services.GetRequiredService<IFileTextsClient>();
        Answer(texts, FileTextPages.State(FileTextState.Pending));

        var component = Render(ctx, file);
        await FilePreviewHeaderMenu.Select(component, action);

        using (Assert.EnterMultipleScope())
        {
            await texts.Received(1).RequestFileText(file.FileId, "", tier, Arg.Is<int?>(static page => page == null), Arg.Any<CancellationToken>());
            Assert.That(component.Find(".ec-preview-message-title").TextContent, Is.EqualTo("Text se připravuje"));
        }
    }

    [Test]
    public async Task ARefusedRequestSaysWhy()
    {
        await using var ctx = NewContext();
        var texts = ctx.Services.GetRequiredService<IFileTextsClient>();
        Answer(texts, FileTextPages.State(FileTextState.NotTranscribed, FileTextReason.WithoutModel));
        texts
            .RequestFileText(Arg.Any<Guid>(), Arg.Any<string?>(), Arg.Any<AiModelTier?>(), Arg.Any<int?>(), Arg.Any<CancellationToken>())
            .Returns(static _ => Task.FromException(new ApiException(HttpStatusCode.Conflict, $$"""{"title":"{{FileProblems.TranscriptionRunning}}"}""")));

        var component = Render(ctx, File("Výzva.pdf"));
        await FilePreviewHeaderMenu.Select(component, "Přepsat text silným modelem");

        Assert.That(component.Find(".ec-preview-alert").TextContent, Is.EqualTo("Soubor se právě přepisuje. Zkuste to, až přepis skončí."));
    }

    [Test]
    public async Task AnAttachmentHasATextOfItsOwnAndItsMarksRollUp()
    {
        await using var ctx = NewContext();
        var file = File("Zpráva.zfo") with { IsFlagged = true, IsTextMissing = true };
        var texts = ctx.Services.GetRequiredService<IFileTextsClient>();
        Answer(texts, FileTextPages.Text("Text."));
        texts
            .ListFileTexts(file.FileId, 1, Arg.Any<CancellationToken>())
            .Returns(new FileTextListResponse { Version = 1, IsUnpacked = true, Items = [Item("", "Zpráva.zfo"), Item("1", "Smlouva.pdf.p7m"), Item("1/1", "Smlouva.pdf", flag: "Důvod."), Item("2", "Foto.jpg", missing: true)] });

        var component = Render(ctx, [file], SyntheticZfo.Message(("Smlouva.pdf.p7m", [1]), ("Foto.jpg", [2])));
        await component.WaitForAssertionAsync(() => Assert.That(component.FindAll(".ec-preview-data-message-attachment"), Has.Count.EqualTo(2)));
        var marks = component.FindAll(".ec-preview-data-message-attachment").Select(static row => row.QuerySelector(".ec-file-marks")?.TextContent.Trim()).ToArray();

        await component.FindAll(".ec-preview-data-message-attachment-open")[1].ClickAsync(new MouseEventArgs());
        await ShowText(component);
        await component.Find(AttachmentMenu).ClickAsync(new MouseEventArgs());
        var first = component.Find("[role=menuitem]").TextContent.Trim();
        await component.FindAll("[role=menuitem]").Single(static item => string.Equals(item.TextContent.Trim(), "Přepsat text silným modelem", StringComparison.Ordinal)).ClickAsync(new MouseEventArgs());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(marks, Is.EqualTo(["Pokyny pro AI", "Chybí přepis"]), "an attachment answers for the file it signs");
            Assert.That(first, Is.EqualTo("Upravit"), "the text of an attachment is edited as that of the file");
            await texts.Received().ReadFileText(file.FileId, 1, "2", Arg.Is<int?>(static number => number == null), 1, Arg.Any<CancellationToken>());
            await texts.Received(1).RequestFileText(file.FileId, "2", AiModelTier.Strong, Arg.Is<int?>(static page => page == null), Arg.Any<CancellationToken>());
        }
    }

    [Test]
    public async Task AnEmailInsideASignedFileMarksItsAttachmentsAndOpensNone()
    {
        await using var ctx = NewContext();
        var file = File("Zpráva.eml.p7m") with { IsFlagged = true };
        ctx.Services
            .GetRequiredService<IFileTextsClient>()
            .ListFileTexts(file.FileId, 1, Arg.Any<CancellationToken>())
            .Returns(new FileTextListResponse { Version = 1, IsUnpacked = true, Items = [Item("", "Zpráva.eml.p7m"), Item("1", "Zpráva.eml"), Item("1/1", "priloha.txt", flag: "Důvod.")] });

        var component = Render(ctx, [file], SignedFile.Sign(Encoding.ASCII.GetBytes(Email), detached: false));
        await component.WaitForAssertionAsync(() => Assert.That(component.FindAll(".ec-file-marks"), Has.Count.EqualTo(1)));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(component.Find(".ec-file-marks").TextContent.Trim(), Is.EqualTo("Pokyny pro AI"));
            Assert.That(component.FindAll(".ec-preview-data-message-attachment-open"), Is.Empty);
        }
    }

    [Test]
    public async Task ALateAnswerAboutTheFileBeforeChangesNothing()
    {
        await using var ctx = NewContext();
        var files = new FileListItem[] { File("Výzva.pdf") with { Version = 2, VersionCount = 2, IsFlagged = true }, File("Obálka.jpg") };
        var held = new TaskCompletionSource<IReadOnlyList<FileVersionItem>>();

        var component = Render(ctx, files[1], files[0]);
        component.Render(parameters => parameters
            .Add(static modal => modal.LoadVersions, async (_, _) => await held.Task)
            .Add(static modal => modal.FileId, files[0].FileId));
        component.Render(parameters => parameters.Add(static modal => modal.FileId, files[1].FileId));
        await component.InvokeAsync(() => held.SetResult([]));

        await ctx.Services.GetRequiredService<IFileTextsClient>().DidNotReceive().ListFileTexts(files[0].FileId, Arg.Any<int?>(), Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task ThePreviewShowsTheFlagAndRemovesItAfterAConfirmation()
    {
        await using var ctx = NewContext();
        var file = File("Vyjádření.pdf") with { IsFlagged = true };
        var changed = 0;
        var texts = ctx.Services.GetRequiredService<IFileTextsClient>();
        texts
            .ListFileTexts(file.FileId, 1, Arg.Any<CancellationToken>())
            .Returns(new FileTextListResponse { Version = 1, IsUnpacked = true, Items = [Item("", "Vyjádření.pdf", flag: "Text vyzývá k uzavření spisu.")] });

        Answer(texts, FileTextPages.Text("Text."));

        var component = Render(ctx, [file], more: parameters => parameters.Add(static modal => modal.OnTextChanged, () => changed++));
        await ShowText(component);
        await component.FindAll(".ec-preview-switch button")[0].ClickAsync(new MouseEventArgs());
        var flag = component.Find(".ec-text-flag").TextContent;
        await component.Find(".ec-text-flag button").ClickAsync(new MouseEventArgs());
        await component.FindAll(".ec-modal-footer button").Single(static button => string.Equals(button.TextContent.Trim(), "Zrušit značku", StringComparison.Ordinal)).ClickAsync(new MouseEventArgs());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(flag, Does.Contain("Text vyzývá k uzavření spisu."));
            await texts.Received(1).RemoveFileTextFlag(file.FileId, "", 4, Arg.Any<CancellationToken>());
            Assert.That(changed, Is.EqualTo(1), "the list of files follows");
        }
    }

    [Test]
    public async Task AnOlderVersionShowsItsTextWithoutWaysToChangeIt()
    {
        await using var ctx = NewContext();
        var file = File("Výzva.pdf") with { Version = 2, VersionCount = 2 };
        var texts = ctx.Services.GetRequiredService<IFileTextsClient>();
        Answer(texts, FileTextPages.Text("Text.", flag: "Důvod."));

        var component = Render(ctx, [file], more: static parameters => parameters.Add(static modal => modal.Version, 1));
        await ShowText(component);

        using (Assert.EnterMultipleScope())
        {
            await texts.Received().ReadFileText(file.FileId, 1, "", Arg.Is<int?>(static number => number == null), 1, Arg.Any<CancellationToken>());
            Assert.That(component.FindAll(".ec-text-flag"), Has.Count.EqualTo(1));
            Assert.That(component.FindAll(".ec-text-flag button"), Is.Empty);
            Assert.That(component.FindComponent<FileTextView>().Instance.OnRequestPage.HasDelegate, Is.False);
        }
    }

    private static async Task ShowText(IRenderedComponent<FilePreviewModal> component)
    {
        await component.FindAll(".ec-preview-switch button")[1].ClickAsync(new MouseEventArgs());
    }

    private static void Answer(IFileTextsClient texts, FileTextPage page)
    {
        texts
            .ReadFileText(Arg.Any<Guid>(), Arg.Any<int?>(), Arg.Any<string?>(), Arg.Any<int?>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(page);
    }

    private static BunitContext NewContext()
    {
        var ctx = FrontendContext.Create();
        ctx.Services.AddSingleton(Substitute.For<IFileSignaturesClient>());

        return ctx;
    }

    private static IRenderedComponent<FilePreviewModal> Render(BunitContext ctx, params FileListItem[] files)
    {
        return Render(ctx, files, content: null);
    }

    private static IRenderedComponent<FilePreviewModal> Render(
        BunitContext ctx, IReadOnlyList<FileListItem> files, byte[]? content = null, Action<ComponentParameterCollectionBuilder<FilePreviewModal>>? more = null)
    {
        return ctx.Render<FilePreviewModal>(parameters =>
        {
            parameters
                .Add(static modal => modal.Files, files)
                .Add(static modal => modal.FileId, files[0].FileId)
                .Add(static modal => modal.LoadContent, (_, _, _) => Task.FromResult<Stream>(new MemoryStream(content ?? "%PDF"u8.ToArray())))
                .Add(static modal => modal.LoadVersions, static (_, _) => Task.FromResult<IReadOnlyList<FileVersionItem>>([]))
                .Add(static modal => modal.UploadVersion, static (_, _) => Task.FromResult<(string?, string?)>((null, null)))
                .Add(static modal => modal.Rename, static (_, _, _) => Task.CompletedTask)
                .Add(static modal => modal.Open, value: true);

            more?.Invoke(parameters);
        });
    }

    private static FileTextListItem Item(string part, string name, string? flag = null, bool missing = false)
    {
        return new FileTextListItem
        {
            Part = part,
            Name = name,
            SizeBytes = 10,
            State = missing ? FileTextState.NotTranscribed : FileTextState.Done,
            IsTextMissing = missing,
            TextVersion = missing ? null : 4,
            FlagReason = flag,
        };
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
