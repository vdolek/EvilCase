using Bunit;
using EvilBrains.EvilCase.Api.Client;
using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.App.Components;
using EvilBrains.EvilCase.App.Files;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;

namespace EvilBrains.EvilCase.Tests.Frontend;

public class MainFilePreviewRenderTests
{
    [Test]
    public async Task AVersionUploadDuringAnotherAsksToWaitAndUploadsNothing()
    {
        await using var ctx = FrontendContext.Create();

        var actId = Guid.NewGuid();
        var file = new FileListItem
        {
            FileId = Guid.NewGuid(),
            FileName = "a.txt",
            SizeBytes = 3,
            Created = new DateTime(2025, 9, 2, 10, 0, 0, DateTimeKind.Utc),
            Version = 1,
            VersionCount = 1,
        };
        var actFiles = Substitute.For<IActFilesClient>();
        actFiles.ListActFiles(actId, Arg.Any<CancellationToken>()).Returns(new FileListResponse { Items = [file] });
        ctx.Services.AddSingleton(actFiles);
        ctx.Services.AddSingleton(Substitute.For<IFilesClient>());
        ctx.Services.AddSingleton(Substitute.For<IFileVersionsClient>());
        ctx.Services.AddSingleton(Substitute.For<IMainFileClient>());
        var transfer = new GatedTransfer(file);
        ctx.Services.AddSingleton<IFileTransferClient>(transfer);

        var component = ctx.Render<MainFilePreview>(parameters => parameters
            .Add(static preview => preview.ActId, actId)
            .Add(static preview => preview.FileId, file.FileId));

        await component.WaitForAssertionAsync(() => Assert.That(component.FindComponents<FilePreviewModal>(), Has.Count.EqualTo(1)));

        var input = component.FindComponent<FilePreviewModal>().FindComponent<InputFile>().Instance;
        var first = component.InvokeAsync(async () => await input.OnChange.InvokeAsync(Change("a.txt")));

        await component.WaitForAssertionAsync(() => Assert.That(transfer.Uploads, Is.EqualTo(1)));

        var second = component.InvokeAsync(async () => await input.OnChange.InvokeAsync(Change("b.txt")));

        await component.WaitForAssertionAsync(() => Assert.That(component.Find(".ec-preview-alert").TextContent, Is.EqualTo("Počkejte, až se dokončí nahrávání.")));

        Assert.That(transfer.Uploads, Is.EqualTo(1), "a second version upload of the act waits for the first");

        transfer.Gate.SetResult();
        await Task.WhenAll(first, second);
    }

    private static InputFileChangeEventArgs Change(string fileName)
    {
        return new InputFileChangeEventArgs([new NamedFile(fileName)]);
    }

    private sealed class NamedFile(string name) : IBrowserFile
    {
        public string Name { get; } = name;

        public DateTimeOffset LastModified { get; } = DateTimeOffset.UtcNow;

        public long Size => 1;

        public string ContentType => "text/plain";

        public Stream OpenReadStream(long maxAllowedSize = 512000, CancellationToken cancellationToken = default)
        {
            return new MemoryStream("a"u8.ToArray());
        }
    }

    private sealed class GatedTransfer(FileListItem listed) : IFileTransferClient
    {
        public TaskCompletionSource Gate { get; } = new();

        public int Uploads { get; private set; }

        public Task<FileUploadResult> UploadActFile(Guid actId, IBrowserFile file, CancellationToken token)
        {
            throw new NotSupportedException();
        }

        public async Task<FileUploadResult> UploadFileVersion(Guid fileId, IBrowserFile file, CancellationToken token)
        {
            this.Uploads++;
            await this.Gate.Task;

            return new FileUploadResult { File = listed with { Version = 2, VersionCount = 2 }, Outcome = FileUploadOutcome.NewVersion };
        }

        public Task<Stream> DownloadFileContent(Guid fileId, int? version, CancellationToken token)
        {
            return Task.FromResult<Stream>(new MemoryStream("abc"u8.ToArray()));
        }
    }
}
