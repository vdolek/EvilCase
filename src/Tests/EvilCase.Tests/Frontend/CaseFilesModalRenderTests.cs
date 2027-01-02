using Bunit;
using EvilBrains.EvilCase.Api.Client;
using EvilBrains.EvilCase.Api.Contract.Acts;
using EvilBrains.EvilCase.Api.Contract.Cases;
using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.App.Components;
using EvilBrains.EvilCase.App.Files;
using EvilBrains.EvilCase.Domain.Cases;
using EvilBrains.EvilCase.Tests.Formats;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;

namespace EvilBrains.EvilCase.Tests.Frontend;

public class CaseFilesModalRenderTests
{
    [Test]
    public async Task TheTreeOpensTheCasesOwnActsAndKeepsItsSubCasesClosed()
    {
        await using var ctx = FrontendContext.Create();

        var tree = Serve(ctx);

        var component = Render(ctx, tree.Case.CaseId);

        await component.WaitForElementAsync(".ec-tree");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(RowTitles(component), Is.EqualTo(["Podspis", "Odvolání", "odvolani.pdf", "priloha.pdf"]), "the sub-cases come first, closed, then the case's own acts, open");
            Assert.That(component.Find(".ec-tree-row-case").GetAttribute("aria-expanded"), Is.EqualTo("false"));
        }
    }

    [Test]
    public async Task ExpandingAndCollapsingAllReachEveryLevel()
    {
        await using var ctx = FrontendContext.Create();

        var tree = Serve(ctx);

        var component = Render(ctx, tree.Case.CaseId);

        await component.WaitForElementAsync(".ec-tree");
        await component.Find(".ec-case-files-expand button").ClickAsync(new MouseEventArgs());

        var expanded = RowTitles(component);

        await component.Find(".ec-case-files-actions button[aria-label='Sbalit vše']").ClickAsync(new MouseEventArgs());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(expanded, Is.EqualTo(["Podspis", "Rozhodnutí", "rozhodnuti.pdf", "Odvolání", "odvolani.pdf", "priloha.pdf"]), "expanding all opens the sub-cases and their acts");
            Assert.That(RowTitles(component), Is.EqualTo(["Podspis", "Odvolání"]), "collapsing all leaves the top level only");
        }
    }

    [Test]
    public async Task AClickOnAnActRowTogglesItsFiles()
    {
        await using var ctx = FrontendContext.Create();

        var tree = Serve(ctx);

        var component = Render(ctx, tree.Case.CaseId);

        await component.WaitForElementAsync(".ec-tree");
        await component.Find(".ec-tree-row-act").ClickAsync(new MouseEventArgs());

        var collapsed = component.FindAll(".ec-tree-row-file").Count;

        await component.Find(".ec-tree-row-act").ClickAsync(new MouseEventArgs());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(collapsed, Is.Zero);
            Assert.That(component.FindAll(".ec-tree-row-file"), Has.Count.EqualTo(2), "a second click opens the act again");
        }
    }

    [Test]
    public async Task AFailedLoadOffersARetry()
    {
        await using var ctx = FrontendContext.Create();

        var tree = Tree();
        var casesClient = Substitute.For<ICasesClient>();
        casesClient
            .GetCaseFileTree(tree.Case.CaseId, Arg.Any<CancellationToken>())
            .Returns(Task.FromException<CaseFileTree>(new HttpRequestException()), Task.FromResult(tree));
        ctx.Services.AddSingleton(casesClient);

        var component = Render(ctx, tree.Case.CaseId);

        await component.WaitForElementAsync(".ec-card-error");
        await component.Find(".ec-card-error button").ClickAsync(new MouseEventArgs());

        await component.WaitForAssertionAsync(
            () => Assert.That(RowTitles(component), Is.EqualTo(["Podspis", "Odvolání", "odvolani.pdf", "priloha.pdf"]), "the retried tree opens as a first load does"));
    }

    [Test]
    public async Task AFilePreviewPagesOverTheFilesOfItsActOnly()
    {
        await using var ctx = FrontendContext.Create();

        var tree = Serve(ctx);
        var act = tree.Acts[0];

        ServeFiles(ctx, tree);

        var component = Render(ctx, tree.Case.CaseId);

        await component.WaitForElementAsync(".ec-tree");
        await component.Find(".ec-tree-file-name").ClickAsync(new MouseEventArgs());
        await component.WaitForElementAsync("button[aria-label='Další soubor']");
        await component.Find("button[aria-label='Další soubor']").ClickAsync(new MouseEventArgs());

        var preview = component.FindComponent<FilePreviewModal>();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(preview.Instance.Files.Select(static file => file.FileId), Is.EqualTo(act.Files.Select(static file => file.FileId)), "the preview pages over the act's files");
            Assert.That(preview.Instance.FileId, Is.EqualTo(act.Files[1].FileId), "a step shows the act's next file");
        }
    }

    [Test]
    public async Task ASearchShowsTheMatchesWithWhatHoldsThemAndClearingItRestoresTheExpansion()
    {
        await using var ctx = FrontendContext.Create();

        var tree = Serve(ctx);

        var component = Render(ctx, tree.Case.CaseId);

        await component.WaitForElementAsync(".ec-tree");
        await component.Find(".ec-case-files-actions button[aria-label='Sbalit vše']").ClickAsync(new MouseEventArgs());

        Search(component, "ROZHODNUTI");

        var found = RowTitles(component);
        var marks = component
            .FindAll(".ec-tree mark.ec-hit")
            .Select(static mark => mark.TextContent)
            .ToList();

        CancelSearch(component);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(found, Is.EqualTo(["Podspis", "Rozhodnutí", "rozhodnuti.pdf"]), "case and diacritics are ignored, the way down to the match is open, the other branch hidden");
            Assert.That(marks, Is.EqualTo(["Rozhodnutí", "rozhodnuti"]), "the matching text is marked");
            Assert.That(RowTitles(component), Is.EqualTo(["Podspis", "Odvolání"]), "the expansion from before the search comes back");
        }
    }

    [Test]
    public async Task TheSearchTakesTheTitlesPlaceShowsTheMatchingFilesAndEscapeEndsIt()
    {
        await using var ctx = FrontendContext.Create();

        var tree = Serve(ctx);

        var component = Render(ctx, tree.Case.CaseId);

        await component.WaitForElementAsync(".ec-tree");

        Search(component, "priloha");

        var searching = new
        {
            Count = component.Find(".ec-case-files-count").TextContent,
            Title = component.FindAll(".ec-preview-name").Count,
            Expand = component.FindAll(".ec-case-files-expand").Count,
        };

        await component.Find("#case-files-search").KeyDownAsync(new KeyboardEventArgs { Key = "Escape" });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(searching.Count, Is.EqualTo("1 z 3 souborů"), "the count is the matching files of all files");
            Assert.That(searching.Title, Is.Zero, "the field replaces the title");
            Assert.That(searching.Expand, Is.Zero, "expanding all waits while searching");
            Assert.That(component.FindAll("#case-files-search"), Is.Empty, "Escape ends the search");
            Assert.That(component.Find(".ec-preview-name").TextContent, Is.EqualTo("Soubory spisu"));
            Assert.That(RowTitles(component), Is.EqualTo(["Podspis", "Odvolání", "odvolani.pdf", "priloha.pdf"]));
        }
    }

    [Test]
    public async Task AFileNameMatchShowsOnlyThatFileUnderItsOpenAct()
    {
        await using var ctx = FrontendContext.Create();

        var tree = Serve(ctx);

        var component = Render(ctx, tree.Case.CaseId);

        await component.WaitForElementAsync(".ec-tree");

        Search(component, "priloha");

        Assert.That(RowTitles(component), Is.EqualTo(["Odvolání", "priloha.pdf"]));
    }

    [Test]
    public async Task AMatchingActOrCaseShowsEverythingBelowIt()
    {
        await using var ctx = FrontendContext.Create();

        var tree = Serve(ctx);

        var component = Render(ctx, tree.Case.CaseId);

        await component.WaitForElementAsync(".ec-tree");

        Search(component, "odvolání");

        var act = RowTitles(component);

        Search(component, "podspis");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(act, Is.EqualTo(["Odvolání", "odvolani.pdf", "priloha.pdf"]), "a matching act shows all its files");
            Assert.That(RowTitles(component), Is.EqualTo(["Podspis", "Rozhodnutí", "rozhodnuti.pdf"]), "a matching case shows all its acts and files");
        }
    }

    [Test]
    public async Task ASearchWithoutAMatchShowsAnEmptyState()
    {
        await using var ctx = FrontendContext.Create();

        var tree = Serve(ctx);

        var component = Render(ctx, tree.Case.CaseId);

        await component.WaitForElementAsync(".ec-tree");

        Search(component, "zzz");

        var empty = component.Find(".ec-empty-text").TextContent;
        var treeShown = component.FindAll(".ec-tree").Count;

        Search(component, "přestupek");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(empty, Is.EqualTo("Nic nenalezeno."));
            Assert.That(treeShown, Is.Zero);
            Assert.That(component.FindAll(".ec-tree"), Is.Empty, "the case's own title has no row, so it is not searched");
        }
    }

    [Test]
    public async Task AFileRowOpensThePreviewInPlaceOfTheTreeAndBackReturnsToItAsItWas()
    {
        await using var ctx = FrontendContext.Create();

        var tree = Serve(ctx);

        ServeFiles(ctx, tree);

        var component = Render(ctx, tree.Case.CaseId);

        await component.WaitForElementAsync(".ec-tree");

        Search(component, "priloha");

        await component.Find(".ec-tree-row-file").ClickAsync(new MouseEventArgs());
        await component.WaitForElementAsync(".ec-preview-back");
        await component.WaitForAssertionAsync(() => Assert.That(component.FindAll(".ec-tree"), Is.Empty));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(component.FindAll("dialog"), Has.Count.EqualTo(1), "the preview takes the place of the tree, no second window stands over it");
            Assert.That(component.FindAll(".ec-tree"), Is.Empty);
            Assert.That(component.Find(".ec-preview-name").TextContent, Is.EqualTo("priloha.pdf"));
            Assert.That(component.Find(".ec-preview-back").TextContent.Trim(), Is.EqualTo("Strom"));
        }

        await component.Find("button[aria-label='Zpět na strom']").ClickAsync(new MouseEventArgs());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(component.Find("#case-files-search").GetAttribute("value"), Is.EqualTo("priloha"), "the search stays");
            Assert.That(RowTitles(component), Is.EqualTo(["Odvolání", "priloha.pdf"]), "the tree is as it was left");
        }
    }

    [Test]
    public async Task OnlyTheRowItselfOpensAFileNotItsDownloadOrItsStar()
    {
        await using var ctx = FrontendContext.Create();

        var tree = Serve(ctx, mainFile: true);

        ServeFiles(ctx, tree);

        var component = Render(ctx, tree.Case.CaseId);

        await component.WaitForElementAsync(".ec-tree");
        await component.Find(".ec-tree-main-file").ClickAsync(new MouseEventArgs());
        await component.Find(".ec-tree-row-file button[aria-label^='Stáhnout']").ClickAsync(new MouseEventArgs());

        var files = ctx.Services.GetRequiredService<StubBrowserFiles>();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(component.FindAll(".ec-tree"), Has.Count.EqualTo(1), "the star and the download leave the tree");
            Assert.That(files.Downloaded, Has.Count.EqualTo(1));
        }
    }

    [Test]
    public async Task TheMaximizedStateIsOneStateOfTheWholeWindow()
    {
        await using var ctx = FrontendContext.Create();

        var tree = Serve(ctx);

        ServeFiles(ctx, tree);

        var component = Render(ctx, tree.Case.CaseId);

        await component.WaitForElementAsync(".ec-tree");
        await component.Find(".ec-modal-maximize button").ClickAsync(new MouseEventArgs());
        await component.Find(".ec-tree-row-file").ClickAsync(new MouseEventArgs());
        await component.WaitForElementAsync(".ec-preview-back");
        await component.WaitForAssertionAsync(() => Assert.That(component.FindAll(".ec-tree"), Is.Empty));

        var preview = component.Find("dialog").ClassList.Contains("ec-modal-maximized");

        await component.Find(".ec-modal-maximize button").ClickAsync(new MouseEventArgs());
        await component.Find("button[aria-label='Zpět na strom']").ClickAsync(new MouseEventArgs());

        var restored = !component.Find("dialog").ClassList.Contains("ec-modal-maximized");

        await component.Find(".ec-modal-maximize button").ClickAsync(new MouseEventArgs());
        await component.Find(".ec-tree-row-file").ClickAsync(new MouseEventArgs());
        await component.WaitForElementAsync(".ec-preview-back");
        await component.WaitForAssertionAsync(() => Assert.That(component.FindAll(".ec-tree"), Is.Empty));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(preview, Is.True, "the preview opens as the tree was");
            Assert.That(restored, Is.True, "a restore in the preview holds in the tree");
            Assert.That(component.Find("dialog").ClassList, Does.Contain("ec-modal-maximized"), "a maximize in the tree holds in the preview");
        }
    }

    [Test]
    public async Task ABackFromAZfoAttachmentLeadsToTheMessageAndFromTheMessageToTheTree()
    {
        await using var ctx = FrontendContext.Create();

        var root = Case("Přestupek");
        var tree = new CaseFileTree { Case = root, Acts = [Act(root, "Doručení", "Zpráva.zfo")] };
        var casesClient = Substitute.For<ICasesClient>();
        casesClient.GetCaseFileTree(root.CaseId, Arg.Any<CancellationToken>()).Returns(Task.FromResult(tree));
        ctx.Services.AddSingleton(casesClient);
        ctx.Services.AddSingleton<IFileTransferClient>(new ContentTransfer(SyntheticZfo.Message(("Poučení.txt", "Poučení o odvolání."u8.ToArray()))));
        ctx.Services.AddSingleton(Substitute.For<IFileSignaturesClient>());
        ServeFiles(ctx, tree);

        var component = Render(ctx, root.CaseId);

        await component.WaitForElementAsync(".ec-tree");
        await component.Find(".ec-tree-row-file").ClickAsync(new MouseEventArgs());
        await component.WaitForElementAsync(".ec-preview-data-message-attachment-open");
        await component.Find(".ec-preview-data-message-attachment-open").ClickAsync(new MouseEventArgs());

        await component.WaitForAssertionAsync(() => Assert.That(component.Find(".ec-preview-name").TextContent, Is.EqualTo("Poučení.txt")));
        Assert.That(component.Find(".ec-preview-back").TextContent.Trim(), Is.EqualTo("Zpráva"), "an attachment goes back to its message");

        await component.Find("button[aria-label='Zpět na zprávu']").ClickAsync(new MouseEventArgs());

        await component.WaitForAssertionAsync(() =>
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(component.Find(".ec-preview-name").TextContent, Is.EqualTo("Zpráva.zfo"));
                Assert.That(component.Find(".ec-preview-back").TextContent.Trim(), Is.EqualTo("Strom"), "the message goes back to the tree");
            }
        });

        await component.Find("button[aria-label='Zpět na strom']").ClickAsync(new MouseEventArgs());

        Assert.That(component.FindAll(".ec-tree"), Has.Count.EqualTo(1));
    }

    private static CaseListItem Case(string title)
    {
        return new CaseListItem
        {
            CaseId = Guid.CreateVersion7(),
            CaseNumber = "EC/20260821-001",
            Title = title,
            Date = new DateOnly(2026, 8, 21),
            Status = CaseStatus.Active,
            Changed = DateTime.UtcNow,
        };
    }

    private static void Search(IRenderedComponent<CaseFilesModal> component, string term)
    {
        if (component.FindAll("#case-files-search").Count == 0)
            component.Find("button[aria-label='Hledat']").Click();

        component.Find("#case-files-search").Input(term);
    }

    private static void CancelSearch(IRenderedComponent<CaseFilesModal> component)
    {
        component.FindAll("button").Single(static button => string.Equals(button.TextContent.Trim(), "Zrušit", StringComparison.Ordinal)).Click();
    }

    private static void ServeFiles(BunitContext ctx, CaseFileTree tree)
    {
        var actFilesClient = Substitute.For<IActFilesClient>();

        void ServeNode(CaseFileTree node)
        {
            foreach (var act in node.Acts)
                actFilesClient.ListActFiles(act.Act.ActId, Arg.Any<CancellationToken>()).Returns(Task.FromResult(new FileListResponse { Items = act.Files }));

            foreach (var subCase in node.SubCases)
                ServeNode(subCase);
        }

        ServeNode(tree);

        ctx.Services.AddSingleton(actFilesClient);
        ctx.Services.AddSingleton(Substitute.For<IFileVersionsClient>());
        ctx.Services.AddSingleton(Substitute.For<IFilesClient>());
        ctx.Services.AddSingleton(Substitute.For<IMainFileClient>());
    }

    private static CaseFileTree Serve(BunitContext ctx, bool mainFile = false)
    {
        var tree = Tree();

        if (mainFile)
        {
            var act = tree.Acts[0];

            tree = tree with { Acts = [act with { Files = [act.Files[0] with { IsMain = true }, .. act.Files.Skip(1)] }] };
        }

        var casesClient = Substitute.For<ICasesClient>();
        casesClient.GetCaseFileTree(tree.Case.CaseId, Arg.Any<CancellationToken>()).Returns(Task.FromResult(tree));
        ctx.Services.AddSingleton(casesClient);

        return tree;
    }

    private static CaseFileTree Tree()
    {
        var root = Case("Přestupek");
        var subCase = Case("Podspis");

        return new CaseFileTree
        {
            Case = root,
            SubCases = [new CaseFileTree { Case = subCase, Acts = [Act(subCase, "Rozhodnutí", "rozhodnuti.pdf")] }],
            Acts = [Act(root, "Odvolání", "odvolani.pdf", "priloha.pdf")],
        };
    }

    private static ActFileTree Act(CaseListItem owner, string title, params string[] fileNames)
    {
        return new ActFileTree
        {
            Act = new ActListItem
            {
                ActId = Guid.CreateVersion7(),
                CaseId = owner.CaseId,
                CaseNumber = owner.CaseNumber,
                CaseTitle = owner.Title,
                ActNumber = "1",
                Title = title,
                Date = new DateOnly(2026, 8, 21),
                Changed = DateTime.UtcNow,
            },
            Files =
            [
                .. fileNames.Select(static fileName => new FileListItem
                {
                    FileId = Guid.CreateVersion7(),
                    FileName = fileName,
                    SizeBytes = 1024,
                    Created = DateTime.UtcNow,
                    Version = 1,
                    VersionCount = 1,
                }),
            ],
        };
    }

    private static IRenderedComponent<CaseFilesModal> Render(BunitContext ctx, Guid caseId)
    {
        return ctx.Render<CaseFilesModal>(parameters => parameters.Add(static modal => modal.CaseId, caseId));
    }

    private static List<string> RowTitles(IRenderedComponent<CaseFilesModal> component)
    {
        return
        [
            .. component
                .FindAll(".ec-tree-row .ec-tree-name")
                .Select(static name => name.TextContent),
        ];
    }

    private sealed class ContentTransfer(byte[] content) : IFileTransferClient
    {
        public Task<FileUploadResult> UploadActFile(Guid actId, IBrowserFile file, CancellationToken token)
        {
            throw new NotSupportedException();
        }

        public Task<FileUploadResult> UploadFileVersion(Guid fileId, IBrowserFile file, CancellationToken token)
        {
            throw new NotSupportedException();
        }

        public Task<Stream> DownloadFileContent(Guid fileId, int? version, CancellationToken token)
        {
            return Task.FromResult<Stream>(new MemoryStream(content));
        }
    }
}
