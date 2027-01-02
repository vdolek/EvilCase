using AngleSharp.Dom;
using Bunit;
using EvilBrains.EvilCase.Api.Client;
using EvilBrains.EvilCase.Api.Contract.Acts;
using EvilBrains.EvilCase.Api.Contract.Cases;
using EvilBrains.EvilCase.Api.Contract.Contacts;
using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.Api.Contract.Labels;
using EvilBrains.EvilCase.App.Files;
using EvilBrains.EvilCase.App.Pages;
using EvilBrains.EvilCase.Domain.Cases;
using EvilBrains.EvilCase.Domain.Contacts;
using EvilBrains.EvilCase.Tests.Formats;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace EvilBrains.EvilCase.Tests.Frontend;

public class NewActRenderTests
{
    [Test]
    public void TheFormForAnActOfACaseRenders()
    {
        using var ctx = FrontendContext.Create();

        var caseId = Guid.CreateVersion7();

        Serve(ctx, caseId);

        var component = Render(ctx, caseId);

        component.WaitForAssertion(() => Assert.That(component.FindComponents<InputText>(), Is.Not.Empty));
    }

    [Test]
    public void TheFormForAnActWithoutACaseRenders()
    {
        using var ctx = FrontendContext.Create();

        Serve(ctx, Guid.CreateVersion7());

        var component = Render(ctx, caseId: null);

        Assert.That(component.FindComponents<InputText>(), Is.Not.Empty);
    }

    [Test]
    public async Task PickingOutgoingPrefillsInProgress()
    {
        await using var ctx = FrontendContext.Create();

        var component = RenderInCase(ctx);

        await component.Find("#act-direction-outgoing").ClickAsync(new MouseEventArgs());

        Assert.That(Pressed(component), Is.EqualTo(["act-status-in-progress"]), "an outgoing act with no status yet starts in progress");
    }

    [Test]
    public async Task PickingOutgoingKeepsAStatusAlreadyPicked()
    {
        await using var ctx = FrontendContext.Create();

        var component = RenderInCase(ctx);

        await component.Find("#act-status-sent").ClickAsync(new MouseEventArgs());
        await component.Find("#act-direction-outgoing").ClickAsync(new MouseEventArgs());

        Assert.That(Pressed(component), Is.EqualTo(["act-status-sent"]), "the prefill never overwrites a status the user chose");
    }

    [Test]
    public async Task PickingIncomingLeavesTheStatusEmpty()
    {
        await using var ctx = FrontendContext.Create();

        var component = RenderInCase(ctx);

        await component.Find("#act-direction-incoming").ClickAsync(new MouseEventArgs());

        Assert.That(Pressed(component), Is.Empty, "only an outgoing act gets a status prefilled");
    }

    [Test]
    public void FilesFromTheCaseMakeTheFirstMainAndNameTheAct()
    {
        using var ctx = FrontendContext.Create();

        var component = RenderWithFiles(ctx, Held(1, "Rozhodnutí.pdf"), Held(2, "Obálka.jpg"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(MainFiles(component), Is.EqualTo(["Rozhodnutí.pdf"]), "the first file of the list is main");
            Assert.That(Title(component), Is.EqualTo("Rozhodnutí"), "the title comes from the main file without its extension");
        }
    }

    [Test]
    public async Task MovingTheMainFileRenamesAnUntouchedTitleAndUnsettingItKeepsIt()
    {
        await using var ctx = FrontendContext.Create();

        var component = RenderWithFiles(ctx, Held(1, "Rozhodnutí.pdf"), Held(2, "Obálka.jpg"));

        await Star(component, "Obálka.jpg").ClickAsync(new MouseEventArgs());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(MainFiles(component), Is.EqualTo(["Obálka.jpg"]));
            Assert.That(Title(component), Is.EqualTo("Obálka"), "a title the user has not edited follows the main file");
        }

        await Star(component, "Obálka.jpg").ClickAsync(new MouseEventArgs());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(MainFiles(component), Is.Empty);
            Assert.That(Title(component), Is.EqualTo("Obálka"), "unsetting the main file keeps the title");
        }
    }

    [Test]
    public async Task ATypedTitleOutlivesANewMainFile()
    {
        await using var ctx = FrontendContext.Create();

        var component = RenderWithFiles(ctx, Held(1, "Rozhodnutí.pdf"), Held(2, "Obálka.jpg"));

        await component.Find("#act-title").ChangeAsync(new ChangeEventArgs { Value = "Odvolání" });
        await Star(component, "Obálka.jpg").ClickAsync(new MouseEventArgs());

        Assert.That(Title(component), Is.EqualTo("Odvolání"), "a title the user typed is never overwritten");
    }

    [Test]
    public async Task TextStillBeingTypedOutlivesAttachedFiles()
    {
        await using var ctx = FrontendContext.Create();

        ServeContacts(ctx);

        var component = RenderInCase(ctx);
        var browserFiles = ctx.Services.GetRequiredService<StubBrowserFiles>();
        browserFiles.Picks.Enqueue([Held(1, "Zpráva.zfo")]);
        browserFiles.HeldContents[1] = SyntheticZfo.Message();

        // Only input events: the fields still have focus, so no change event has fired.
        await component.Find("#act-title").InputAsync(new ChangeEventArgs { Value = "Odvolání" });
        await component.Find("#act-external-number").InputAsync(new ChangeEventArgs { Value = "MT-7/2026" });
        await component.Find("#act-files-input").ChangeAsync(new ChangeEventArgs());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(component.Find("#act-date").GetAttribute("value"), Is.EqualTo("3. 3. 2026"), "the attached message prefills the act");
            Assert.That(Title(component), Is.EqualTo("Odvolání"), "a typed title is never overwritten");
            Assert.That(component.Find("#act-external-number").GetAttribute("value"), Is.EqualTo("MT-7/2026"), "a typed number is never overwritten");
        }
    }

    [Test]
    public async Task RemovingTheMainFileMakesTheNextOneMain()
    {
        await using var ctx = FrontendContext.Create();

        var component = RenderWithFiles(ctx, Held(1, "Rozhodnutí.pdf"), Held(2, "Obálka.jpg"));

        await component.Find("[aria-label='Odebrat Rozhodnutí.pdf']").ClickAsync(new MouseEventArgs());

        var files = ctx.Services.GetRequiredService<StubBrowserFiles>();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(MainFiles(component), Is.EqualTo(["Obálka.jpg"]), "the new first file becomes main");
            Assert.That(Title(component), Is.EqualTo("Obálka"));
            Assert.That(files.Released, Is.EqualTo([1]), "a removed file is let go");
        }
    }

    [Test]
    public async Task APickedFileJoinsTheListWithoutTakingTheMainMark()
    {
        await using var ctx = FrontendContext.Create();

        var component = RenderWithFiles(ctx, Held(1, "Rozhodnutí.pdf"));

        var files = ctx.Services.GetRequiredService<StubBrowserFiles>();
        files.Picks.Enqueue([Held(2, "Obálka.jpg")]);
        await component.Find("#act-files-input").ChangeAsync(new ChangeEventArgs());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(component.FindAll(".ec-act-files .ec-file-row"), Has.Count.EqualTo(2));
            Assert.That(MainFiles(component), Is.EqualTo(["Rozhodnutí.pdf"]), "a list with a main file keeps it");
        }
    }

    [Test]
    public async Task AFileOverTheLimitBlocksTheSubmit()
    {
        await using var ctx = FrontendContext.Create();

        var component = RenderWithFiles(ctx, new HeldFile(1, "Záznam.mp4", FileLimits.MaxUploadBytes + 1));

        await Submit(component).ClickAsync(new MouseEventArgs());

        var actsClient = ctx.Services.GetRequiredService<IActsClient>();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(component.FindAll(".ec-field-error .validation-message").Select(static message => message.TextContent), Has.Some.StartsWith("Záznam.mp4: soubor je větší než"));
            Assert.That(actsClient.ReceivedCalls(), Is.Empty, "no act is created with a file the upload refuses");
        }
    }

    [Test]
    public async Task TheChosenMainFileBecomesTheActsAfterTheUpload()
    {
        await using var ctx = FrontendContext.Create();

        var (component, transfer, mainFiles, actId) = await SubmitWithFiles(ctx, static async component => await Star(component, "Obálka.jpg").ClickAsync(new MouseEventArgs()));

        await mainFiles.Received(1).SetMainFile(transfer.Stored["Obálka.jpg"], Arg.Any<CancellationToken>());
        var navigation = ctx.Services.GetRequiredService<NavigationManager>();
        Assert.That(navigation.Uri, Does.EndWith($"/acts/{actId}"), "the act's detail opens");
    }

    [Test]
    public async Task NoMainFileUnsetsTheOneTheUploadMade()
    {
        await using var ctx = FrontendContext.Create();

        var (_, transfer, mainFiles, _) = await SubmitWithFiles(ctx, static async component => await Star(component, "Rozhodnutí.pdf").ClickAsync(new MouseEventArgs()));

        await mainFiles.Received(1).UnsetMainFile(transfer.Stored["Rozhodnutí.pdf"], Arg.Any<CancellationToken>());
        Assert.That(mainFiles.ReceivedCalls().Count(), Is.EqualTo(1), "the act ends without a main file and nothing else changes");
    }

    [Test]
    public async Task AChosenMainFileThatFailsToUploadLeavesTheActWithoutOne()
    {
        await using var ctx = FrontendContext.Create();

        var (_, transfer, mainFiles, _) = await SubmitWithFiles(
            ctx, static async component => await Star(component, "Obálka.jpg").ClickAsync(new MouseEventArgs()), failing: "Obálka.jpg");

        await mainFiles.Received(1).UnsetMainFile(transfer.Stored["Rozhodnutí.pdf"], Arg.Any<CancellationToken>());
        Assert.That(mainFiles.ReceivedCalls().Count(), Is.EqualTo(1), "the act carries the form's main file or none, never another one");
    }

    [Test]
    public async Task TheFirstFileAsMainNeedsNoChange()
    {
        await using var ctx = FrontendContext.Create();

        var (_, _, mainFiles, _) = await SubmitWithFiles(ctx, static _ => Task.CompletedTask);

        Assert.That(mainFiles.ReceivedCalls(), Is.Empty, "the server already made the first uploaded file main");
    }

    [Test]
    public async Task AFailedUploadReachesTheActsDetail()
    {
        await using var ctx = FrontendContext.Create();

        var (_, _, _, actId) = await SubmitWithFiles(ctx, static _ => Task.CompletedTask, failing: "Obálka.jpg");

        var handoff = ctx.Services.GetRequiredService<IActFileHandoff>();
        var uploaded = handoff.TakeUploaded(actId);

        Assert.That(uploaded?.Failures, Is.EqualTo(["Obálka.jpg: nahrání se nepodařilo."]), "the act stays and its files card names the file that failed");
    }

    [Test]
    public void AReceivedDataMessagePrefillsTheActFromItsEnvelope()
    {
        using var ctx = FrontendContext.Create();

        ServeContacts(ctx, Contact("Jiný úřad", "tst00010"), Contact("Testovací úřad", "TST0001"));

        var component = RenderWithFiles(ctx, Held(1, "Zpráva.zfo"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Title(component), Is.EqualTo("Rozhodnutí o přestupku"), "the title comes from the message's subject");
            Assert.That(component.Find("#act-date").GetAttribute("value"), Is.EqualTo("3. 3. 2026"), "the date is the day the message was delivered, not dropped in the box");
            Assert.That(component.Find("#act-external-number").GetAttribute("value"), Is.EqualTo("ČJ-1/2026"), "the external reference number is the sender's");
            Assert.That(PressedDirection(component), Is.EqualTo(["act-direction-incoming"]), "a received message is incoming");
            Assert.That(component.Find("#act-contact").GetAttribute("value"), Is.EqualTo("Testovací úřad"), "the contact is the one whose data box sent the message");
        }
    }

    [Test]
    public async Task AFieldTheUserChangedOutlivesADataMessageMadeMain()
    {
        await using var ctx = FrontendContext.Create();

        ServeContacts(ctx, Contact("Jiný úřad", "tst00010"));

        var component = RenderWithCaseContact(ctx, Contact("Krajský úřad", "tst0003"), Held(1, "Rozhodnutí.pdf"), Held(2, "Zpráva.zfo"));

        await component.Find("#act-date").ChangeAsync(new ChangeEventArgs { Value = "1. 4. 2026" });
        await Star(component, "Zpráva.zfo").ClickAsync(new MouseEventArgs());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(PressedDirection(component), Is.EqualTo(["act-direction-incoming"]));
            Assert.That(Title(component), Is.EqualTo("Rozhodnutí o přestupku"), "an untouched title follows the main file");
            Assert.That(component.Find("#act-date").GetAttribute("value"), Is.EqualTo("1. 4. 2026"), "a date the user picked is never overwritten");
            Assert.That(component.Find("#act-contact").GetAttribute("value"), Is.EqualTo("Krajský úřad"), "no contact has the sender's data box, so the case's contact is picked");
        }
    }

    [Test]
    public void ASentDataMessagePrefillsAnOutgoingActToItsRecipient()
    {
        using var ctx = FrontendContext.Create();

        ServeContacts(ctx, Contact("Jan Testovací", "tst0002"));

        var component = RenderWithFiles(ctx, Held(1, "Zpráva.zfo"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(component.Find("#act-date").GetAttribute("value"), Is.EqualTo("2. 3. 2026"), "a sent message dates the act by its dispatch to the recipient's box");
            Assert.That(PressedDirection(component), Is.EqualTo(["act-direction-outgoing"]), "only the recipient's data box has a contact, so the message was sent");
            Assert.That(component.Find("#act-contact").GetAttribute("value"), Is.EqualTo("Jan Testovací"), "the contact is the recipient's");
            Assert.That(component.Find("#act-external-number").GetAttribute("value"), Is.Empty, "a sent message's reference number is our own");
        }
    }

    [Test]
    public void ADataMessageWithoutAnyContactLeavesTheDirectionEmpty()
    {
        using var ctx = FrontendContext.Create();

        ServeContacts(ctx, Contact("Jiný úřad", "tst00010"));

        var component = RenderWithCaseContact(ctx, caseContact: null, Held(1, "Zpráva.zfo"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(PressedDirection(component), Is.Empty, "the form takes a direction only together with a contact");
            Assert.That(component.Find("#act-contact").GetAttribute("value"), Is.Empty);
        }
    }

    [Test]
    public async Task AnUntouchedExternalNumberFollowsTheMainDataMessage()
    {
        await using var ctx = FrontendContext.Create();

        ServeContacts(ctx);

        var component = RenderWithFiles(ctx, Held(1, "Zpráva.zfo"), Held(2, "Bez čísla.zfo"));

        var withoutNumber = SyntheticZfo.MessageXml(SyntheticZfo.Namespace, [])
            .Replace("<p:dmSenderRefNumber>ČJ-1/2026</p:dmSenderRefNumber>", "<p:dmSenderRefNumber/>", StringComparison.Ordinal);
        ctx.Services.GetRequiredService<StubBrowserFiles>().HeldContents[2] = SyntheticZfo.Sign(withoutNumber);

        await Star(component, "Bez čísla.zfo").ClickAsync(new MouseEventArgs());

        Assert.That(component.Find("#act-external-number").GetAttribute("value"), Is.Empty, "the prefilled number goes with the message that had it");
    }

    [Test]
    public async Task ADataMessageMadeMainReplacesTheContactTheDirectionFilled()
    {
        await using var ctx = FrontendContext.Create();

        ServeContacts(ctx, Contact("Testovací úřad", "tst0001"));

        var component = RenderWithCaseContact(ctx, Contact("Krajský úřad", "tst0003"), Held(1, "Rozhodnutí.pdf"), Held(2, "Zpráva.zfo"));

        await component.Find("#act-direction-incoming").ClickAsync(new MouseEventArgs());
        await Star(component, "Zpráva.zfo").ClickAsync(new MouseEventArgs());

        Assert.That(component.Find("#act-contact").GetAttribute("value"), Is.EqualTo("Testovací úřad"), "the case's contact the direction filled is not the user's own pick");
    }

    private static async Task<(IRenderedComponent<NewAct> Component, ServerTransfer Transfer, IMainFileClient MainFiles, Guid ActId)> SubmitWithFiles(
        BunitContext ctx, Func<IRenderedComponent<NewAct>, Task> beforeSubmit, string? failing = null)
    {
        var transfer = new ServerTransfer(failing);
        ctx.Services.AddSingleton<IFileTransferClient>(transfer);

        var component = RenderWithFiles(ctx, Held(1, "Rozhodnutí.pdf"), Held(2, "Obálka.jpg"));

        var actId = Guid.CreateVersion7();
        var actsClient = ctx.Services.GetRequiredService<IActsClient>();
        actsClient
            .CreateAct(Arg.Any<CreateActRequest>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new ActListItem
            {
                ActId = actId,
                CaseId = Guid.CreateVersion7(),
                CaseNumber = "EC/20260807-001",
                CaseTitle = "Překročení rychlosti",
                ActNumber = "EC/20260807-001/1",
                Title = "Rozhodnutí",
                Date = new DateOnly(2026, 8, 7),
                Changed = DateTime.UtcNow,
            }));

        // The browser raises the upload input's change with the held files in the list's order.
        var browserFiles = ctx.Services.GetRequiredService<StubBrowserFiles>();
        browserFiles.LoadingHeld = async fileIds =>
        {
            var names = new Dictionary<int, string> { [1] = "Rozhodnutí.pdf", [2] = "Obálka.jpg" };
            var picked = new InputFileChangeEventArgs([.. fileIds.Select(fileId => new NamedFile(names[fileId]))]);

            await component.FindComponent<InputFile>().Instance.OnChange.InvokeAsync(picked);
        };

        await beforeSubmit(component);
        await Submit(component).ClickAsync(new MouseEventArgs());

        return (component, transfer, ctx.Services.GetRequiredService<IMainFileClient>(), actId);
    }

    private static IRenderedComponent<NewAct> RenderInCase(BunitContext ctx)
    {
        var caseId = Guid.CreateVersion7();

        Serve(ctx, caseId);

        var component = Render(ctx, caseId);

        component.WaitForAssertion(() => Assert.That(component.FindAll("#act-direction-outgoing"), Is.Not.Empty));

        return component;
    }

    private static IRenderedComponent<NewAct> RenderWithFiles(BunitContext ctx, params HeldFile[] files)
    {
        return RenderWithCaseContact(ctx, caseContact: null, files);
    }

    private static IRenderedComponent<NewAct> RenderWithCaseContact(BunitContext ctx, ContactListItem? caseContact, params HeldFile[] files)
    {
        var caseId = Guid.CreateVersion7();

        Serve(ctx, caseId, caseContact);
        var handoff = ctx.Services.GetRequiredService<IActFileHandoff>();
        handoff.HandPicked(caseId, files);

        // A held ZFO is a message from the data box tst0001 to tst0002.
        var browserFiles = ctx.Services.GetRequiredService<StubBrowserFiles>();
        foreach (var file in files.Where(static file => file.Name.EndsWith(".zfo", StringComparison.Ordinal)))
            browserFiles.HeldContents[file.Id] = SyntheticZfo.Message();

        var component = Render(ctx, caseId);

        component.WaitForAssertion(() => Assert.That(component.FindAll(".ec-act-files .ec-file-row"), Has.Count.EqualTo(files.Length)));

        return component;
    }

    private static HeldFile Held(int fileId, string name)
    {
        return new HeldFile(fileId, name, 1024);
    }

    private static ContactListItem Contact(string name, string dataBoxId)
    {
        return new ContactListItem { ContactId = Guid.CreateVersion7(), Kind = ContactKind.Authority, Name = name, DataBoxId = dataBoxId };
    }

    private static void ServeContacts(BunitContext ctx, params ContactListItem[] contacts)
    {
        var contactsClient = Substitute.For<IContactsClient>();
        contactsClient
            .ListContacts(Arg.Any<ContactListRequest>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new ContactListResponse { Items = contacts, TotalCount = contacts.Length }));

        ctx.Services.AddSingleton(contactsClient);
    }

    private static List<string> MainFiles(IRenderedComponent<NewAct> component)
    {
        var main = component.FindAll(".ec-act-files .ec-file-row")
            .Where(static row => row.QuerySelector(".ec-main-star-on") is not null)
            .Select(static row => row.QuerySelector(".ec-file-name-static")!.TextContent);

        return [.. main];
    }

    private static IElement Star(IRenderedComponent<NewAct> component, string fileName)
    {
        return component.FindAll(".ec-act-files .ec-file-row")
            .Single(row => string.Equals(row.QuerySelector(".ec-file-name-static")!.TextContent, fileName, StringComparison.Ordinal))
            .QuerySelector(".ec-main-star")!;
    }

    private static string? Title(IRenderedComponent<NewAct> component)
    {
        return component.Find("#act-title").GetAttribute("value");
    }

    private static IElement Submit(IRenderedComponent<NewAct> component)
    {
        return component.FindAll(".ec-form-actions button").Single(static button => button.TextContent.Contains("Založit úkon", StringComparison.Ordinal));
    }

    private static List<string?> PressedDirection(IRenderedComponent<NewAct> component)
    {
        return [.. component.FindAll("[aria-label='Směr úkonu'] [aria-pressed=true]").Select(static segment => segment.Id)];
    }

    private static List<string?> Pressed(IRenderedComponent<NewAct> component)
    {
        return [.. component.FindAll("[aria-label='Stav úkonu'] [aria-pressed=true]").Select(static segment => segment.Id)];
    }

    private static void Serve(BunitContext ctx, Guid caseId, ContactListItem? caseContact = null)
    {
        var casesClient = Substitute.For<ICasesClient>();
        casesClient
            .GetCase(caseId, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new CaseDetail
            {
                CaseId = caseId,
                CaseNumber = "EC/20260807-001",
                Date = new DateOnly(2026, 8, 7),
                Title = "Překročení rychlosti",
                Status = CaseStatus.Active,
                Contact = caseContact,
            }));

        var labelsClient = Substitute.For<ILabelsClient>();
        labelsClient
            .ListLabels(Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new LabelListResponse { Items = [] }));

        ctx.Services.AddSingleton(Substitute.For<IActsClient>());
        ctx.Services.AddSingleton(casesClient);
        ctx.Services.TryAddSingleton(Substitute.For<IContactsClient>());
        ctx.Services.AddSingleton(labelsClient);
        ctx.Services.AddSingleton(Substitute.For<IActFilesClient>());
        ctx.Services.AddSingleton(Substitute.For<IFilesClient>());
        ctx.Services.AddSingleton(Substitute.For<IFileVersionsClient>());
        ctx.Services.AddSingleton(Substitute.For<IMainFileClient>());
    }

    private static IRenderedComponent<NewAct> Render(BunitContext ctx, Guid? caseId)
    {
        var navigation = ctx.Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo(caseId is null ? "/acts/new" : $"/acts/new?case={caseId}");

        return ctx.Render<NewAct>();
    }

    /// <summary>
    /// Stores uploads as the server does: the first file of the act is its main file.
    /// </summary>
    private sealed class ServerTransfer(string? failing) : IFileTransferClient
    {
        public Dictionary<string, Guid> Stored { get; } = [];

        public Task<FileUploadResult> UploadActFile(Guid actId, IBrowserFile file, CancellationToken token)
        {
            if (string.Equals(file.Name, failing, StringComparison.Ordinal))
                throw new ApiException(System.Net.HttpStatusCode.InternalServerError, responseBody: null);

            var fileId = Guid.CreateVersion7();
            var main = this.Stored.Count == 0;

            this.Stored[file.Name] = fileId;

            return Task.FromResult(new FileUploadResult
            {
                File = new FileListItem { FileId = fileId, FileName = file.Name, IsMain = main, SizeBytes = file.Size, Created = DateTime.UtcNow, Version = 1, VersionCount = 1 },
                Outcome = FileUploadOutcome.NewFile,
            });
        }

        public Task<FileUploadResult> UploadFileVersion(Guid fileId, IBrowserFile file, CancellationToken token)
        {
            throw new NotSupportedException();
        }

        public Task<Stream> DownloadFileContent(Guid fileId, int? version, CancellationToken token)
        {
            throw new NotSupportedException();
        }
    }

    private sealed class NamedFile(string name) : IBrowserFile
    {
        public string Name { get; } = name;

        public DateTimeOffset LastModified { get; } = DateTimeOffset.UtcNow;

        public long Size => 1;

        public string ContentType => "application/octet-stream";

        public Stream OpenReadStream(long maxAllowedSize = 512000, CancellationToken cancellationToken = default)
        {
            return new MemoryStream("a"u8.ToArray());
        }
    }
}
