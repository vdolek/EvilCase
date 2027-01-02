using System.Text;
using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.Api.Controllers;
using EvilBrains.EvilCase.Business.Files.Links;
using EvilBrains.EvilCase.Business.Files.Text;
using EvilBrains.EvilCase.Domain.Files;
using EvilBrains.EvilCase.Domain.Users;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using static EvilBrains.EvilCase.Tests.Controllers.ProblemAssertions;

namespace EvilBrains.EvilCase.Tests.Controllers;

public class FileLinksControllerTests
{
    private readonly IFileTextWriter texts = Substitute.For<IFileTextWriter>();

    [Test]
    public async Task ALinkOfAnotherKindTakesNoText()
    {
        var response = await this.Upload(FileLinkKind.ActUpload, "text"u8.ToArray());

        AssertProblem(response.Result, 404);
        Assert.That(this.texts.ReceivedCalls(), Is.Empty);
    }

    [Test]
    public async Task ATextThatIsNotUtf8IsRefused()
    {
        var response = await this.Upload(FileLinkKind.TextUpload, [0x50, 0xF8, 0xED]);

        AssertProblem(response.Result, 400);
        Assert.That(this.texts.ReceivedCalls(), Is.Empty, "a text in windows-1250 is not stored with its letters lost");
    }

    [Test]
    public async Task TheTextIsStoredForTheVersionAndThePartOfTheLink()
    {
        this.texts
            .WriteFileText(Arg.Any<Guid>(), version: 3, "2/1", "Žluť", FileTextSource.Api, Arg.Any<CancellationToken>())
            .Returns(new FileTextWriteResult(FileTextWriteFailure.VersionNotCurrent));

        var response = await this.Upload(FileLinkKind.TextUpload, Encoding.UTF8.GetBytes("Žluť"));

        AssertProblem(response.Result, 409);
    }

    private async Task<ActionResult<FileTextVersionItem>> Upload(FileLinkKind kind, byte[] body)
    {
        var links = Substitute.For<IFileLinkWriter>();
        links
            .ConsumeFileLink("secret", Arg.Any<CancellationToken>())
            .Returns(new FileLinkConsumeResult(new ConsumedFileLink { TenantId = Guid.CreateVersion7(), UserId = Guid.CreateVersion7(), Kind = kind, TargetId = Guid.CreateVersion7(), Version = 3, Part = "2/1" }));

        var controller = new FileLinksController { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        controller.Request.Body = new MemoryStream(body);

        return await controller.UploadLinkedFileText(links, this.texts, Substitute.For<IUserContext>(), "secret", CancellationToken.None);
    }
}
