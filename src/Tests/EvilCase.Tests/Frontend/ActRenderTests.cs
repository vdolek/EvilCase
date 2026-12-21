using Bunit;
using EvilBrains.EvilCase.Api.Client;
using EvilBrains.EvilCase.Api.Contract.Acts;
using EvilBrains.EvilCase.Api.Contract.Comments;
using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.Api.Contract.Labels;
using EvilBrains.EvilCase.App.Components;
using EvilBrains.EvilCase.App.Files;
using EvilBrains.EvilCase.App.Models;
using EvilBrains.EvilCase.App.Pages;
using EvilBrains.EvilCase.Domain.Acts;
using EvilBrains.EvilCase.Domain.Cases;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;

namespace EvilBrains.EvilCase.Tests.Frontend;

public class ActRenderTests
{
    [Test]
    public void TheActRenders()
    {
        using var ctx = FrontendContext.Create();

        var actId = Guid.CreateVersion7();

        Serve(ctx, actId, Detail(actId, status: null));

        var component = ctx.Render<Act>(parameters => parameters.Add(static page => page.ActId, actId));

        // A second render diffs the keyed cards again, which threw when two of them shared a key.
        component.Render();

        Assert.That(component.FindComponents<CommentsCard>(), Has.Count.EqualTo(1));
    }

    [Test]
    public async Task MarkingAsSentWritesTheStatusAndTheDateAndShowsThem()
    {
        await using var ctx = FrontendContext.Create();

        var actId = Guid.CreateVersion7();
        var unsent = Detail(actId, ActStatus.InProgress);
        var actsClient = Serve(ctx, actId, unsent);
        actsClient.GetAct(actId, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(unsent), Task.FromResult(unsent with { Status = ActStatus.Sent, Date = new DateOnly(2026, 8, 25) }));

        var component = ctx.Render<Act>(parameters => parameters.Add(static page => page.ActId, actId));

        await component.Find("button[aria-haspopup=menu]").ClickAsync(new MouseEventArgs());
        await component.FindAll("[role=menuitem]").Single(static item => item.TextContent.Contains("Označit jako odesláno", StringComparison.Ordinal)).ClickAsync(new MouseEventArgs());

        await actsClient.Received(1).SetActStatus(actId, Arg.Is<ActStatusRequest>(static request => request.Status == ActStatus.Sent), Arg.Any<CancellationToken>());

        var header = component.Find(".ec-page-header-row").TextContent;
        var date = component.Find(".ec-detail-fact-fixed .ec-detail-fact-value").TextContent;
        var notice = component.Find("[role=status].ec-file-notice").TextContent;

        await component.Find("button[aria-haspopup=menu]").ClickAsync(new MouseEventArgs());

        var items = component.FindAll("[role=menuitem]").Select(static item => item.TextContent).ToList();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(header, Does.Contain("Odesláno").And.Not.Contain("Rozpracováno"), "the header shows the new status at once");
            Assert.That(items, Has.None.Contain("Označit jako odesláno"), "a sent act offers no marking as sent");
            Assert.That(date, Is.EqualTo(DateDisplay.Text(new DateOnly(2026, 8, 25))), "the detail shows the date the server stored");
            Assert.That(notice, Does.Contain("datum je dnešní"), "the confirmation names the new date");
        }
    }

    [Test]
    public async Task TheFilesAnchorCountsTheLoadedFiles()
    {
        await using var ctx = FrontendContext.Create();

        var actId = Guid.CreateVersion7();

        Serve(ctx, actId, Detail(actId, status: null));

        var actFilesClient = ctx.Services.GetRequiredService<IActFilesClient>();

        actFilesClient
            .ListActFiles(actId, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new FileListResponse { Items = [File()] }));

        var component = ctx.Render<Act>(parameters => parameters.Add(static page => page.ActId, actId));

        await component.WaitForAssertionAsync(
            () => Assert.That(
                component.FindAll(".ec-anchor[href$='#files'] .ec-anchor-count").Select(static count => count.TextContent),
                Is.EqualTo(["1"]),
                "the anchor counts the list loaded outside the page's render"),
            TimeSpan.FromSeconds(2));
    }

    [Test]
    public async Task AFailedFilesLoadLeavesTheFilesAnchorWithoutACount()
    {
        await using var ctx = FrontendContext.Create();

        var actId = Guid.CreateVersion7();

        Serve(ctx, actId, Detail(actId, status: null));

        var actFilesClient = ctx.Services.GetRequiredService<IActFilesClient>();

        actFilesClient
            .ListActFiles(actId, Arg.Any<CancellationToken>())
            .Returns(Task.FromException<FileListResponse>(new HttpRequestException()));

        var component = ctx.Render<Act>(parameters => parameters.Add(static page => page.ActId, actId));

        await component.WaitForAssertionAsync(
            () => Assert.That(component.FindAll("#files [role=alert]"), Has.Count.EqualTo(1)),
            TimeSpan.FromSeconds(2));

        Assert.That(component.FindAll(".ec-anchor[href$='#files'] .ec-anchor-count"), Is.Empty, "a list that failed to load has no count");
    }

    [Test]
    public async Task TheDetailOfANewActShowsWhatItsFormFailedToUpload()
    {
        await using var ctx = FrontendContext.Create();

        var actId = Guid.CreateVersion7();

        Serve(ctx, actId, Detail(actId, status: null));

        var filesStates = ctx.Services.GetRequiredService<IFilesStates>();
        var uploaded = filesStates.ForAct(actId);
        uploaded.Failures.Add("Obálka.jpg: nahrání se nepodařilo.");

        var handoff = ctx.Services.GetRequiredService<IActFileHandoff>();
        handoff.HandUploaded(uploaded);

        var component = ctx.Render<Act>(parameters => parameters.Add(static page => page.ActId, actId));

        await component.WaitForAssertionAsync(
            () => Assert.That(
                component.FindAll("#files [role=alert]").Select(static alert => alert.TextContent),
                Is.EqualTo(["Obálka.jpg: nahrání se nepodařilo."]),
                "the files card of the created act names the file its form failed to upload"),
            TimeSpan.FromSeconds(2));
    }

    private static FileListItem File()
    {
        return new FileListItem
        {
            FileId = Guid.CreateVersion7(),
            FileName = "rozhodnuti.pdf",
            SizeBytes = 1024,
            Created = DateTime.UtcNow,
            Version = 1,
            VersionCount = 1,
        };
    }

    private static ActDetail Detail(Guid actId, ActStatus? status)
    {
        return new ActDetail
        {
            ActId = actId,
            CaseId = Guid.CreateVersion7(),
            CaseNumber = "EC/20260807-001",
            CaseTitle = "Spis",
            CaseStatus = CaseStatus.Active,
            ActNumber = "EC/20260807-001/20260807-002",
            Status = status,
            Date = new DateOnly(2026, 8, 7),
            Title = "Úkon",
        };
    }

    private static IActsClient Serve(BunitContext ctx, Guid actId, ActDetail detail)
    {
        var actsClient = Substitute.For<IActsClient>();
        actsClient.GetAct(actId, Arg.Any<CancellationToken>()).Returns(Task.FromResult(detail));

        var labelsClient = Substitute.For<ILabelsClient>();
        labelsClient.ListLabels(Arg.Any<CancellationToken>()).Returns(Task.FromResult(new LabelListResponse { Items = [] }));

        var actFilesClient = Substitute.For<IActFilesClient>();
        actFilesClient.ListActFiles(actId, Arg.Any<CancellationToken>()).Returns(Task.FromResult(new FileListResponse { Items = [] }));

        var actCommentsClient = Substitute.For<IActCommentsClient>();
        actCommentsClient.ListActComments(actId, Arg.Any<CancellationToken>()).Returns(Task.FromResult(new CommentListResponse { Items = [] }));

        ctx.Services.AddSingleton(actsClient);
        ctx.Services.AddSingleton(Substitute.For<IActLabelsClient>());
        ctx.Services.AddSingleton(actCommentsClient);
        ctx.Services.AddSingleton(actFilesClient);
        ctx.Services.AddSingleton(Substitute.For<IFileVersionsClient>());
        ctx.Services.AddSingleton(Substitute.For<IFilesClient>());
        ctx.Services.AddSingleton(Substitute.For<IMainFileClient>());
        ctx.Services.AddSingleton(labelsClient);
        ctx.Services.AddSingleton(Substitute.For<IContactsClient>());

        return actsClient;
    }
}
