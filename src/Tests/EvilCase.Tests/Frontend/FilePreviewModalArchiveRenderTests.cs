using System.IO.Compression;
using Bunit;
using EvilBrains.EvilCase.Api.Client;
using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.App.Components;
using Microsoft.Extensions.DependencyInjection;

namespace EvilBrains.EvilCase.Tests.Frontend;

public class FilePreviewModalArchiveRenderTests
{
    [Test]
    public void AFileOfAnArchiveOpensInThePreviewAndBackListsTheArchiveWithoutLoadingItAgain()
    {
        using var ctx = FrontendContext.Create();
        ctx.Services.AddSingleton(Substitute.For<IFileSignaturesClient>());

        var loads = 0;
        var file = new FileListItem
        {
            FileId = Guid.NewGuid(),
            FileName = "Podklady.zip",
            SizeBytes = 4096,
            Created = new DateTime(2026, 3, 2, 10, 0, 0, DateTimeKind.Utc),
            Version = 1,
            VersionCount = 1,
        };
        var component = ctx.Render<FilePreviewModal>(parameters => parameters
            .Add(static modal => modal.Files, [file])
            .Add(static modal => modal.FileId, file.FileId)
            .Add(
                static modal => modal.LoadContent,
                (_, _, _) =>
                {
                    loads++;

                    return Task.FromResult<Stream>(new MemoryStream(Zip(("Dopisy/Výzva.txt", "Výzva k doplnění."), ("Smlouva.pdf", "%PDF-1.4"))));
                })
            .Add(static modal => modal.LoadVersions, static (_, _) => Task.FromResult<IReadOnlyList<FileVersionItem>>([]))
            .Add(static modal => modal.UploadVersion, static (_, _) => Task.FromResult<(string?, string?)>((null, null)))
            .Add(static modal => modal.Rename, static (_, _, _) => Task.CompletedTask)
            .Add(static modal => modal.Open, value: true));

        component.WaitForAssertion(() =>
        {
            var listed = component.FindAll(".ec-preview-data-message-attachment-open").Select(static item => item.TextContent);

            Assert.That(listed, Is.EqualTo(["Dopisy/Výzva.txt", "Smlouva.pdf"]));
        });
        component.FindAll(".ec-preview-data-message-attachment-open")[0].Click();

        component.WaitForAssertion(() =>
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(component.Find(".ec-preview-name").TextContent, Is.EqualTo("Výzva.txt"));
                Assert.That(component.Find(".ec-preview-meta").TextContent, Does.EndWith("soubor archivu Podklady.zip"));
            }
        });

        component.Find("button[aria-label='Zpět na archiv']").Click();

        component.WaitForAssertion(() =>
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(component.Find(".ec-preview-name").TextContent, Is.EqualTo("Podklady.zip"));
                Assert.That(component.FindAll(".ec-preview-data-message-attachment-open"), Has.Count.EqualTo(2));
                Assert.That(loads, Is.EqualTo(1), "the archive is read once");
            }
        });
    }

    private static byte[] Zip(params (string Name, string Text)[] entries)
    {
        using var stream = new MemoryStream();

        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (name, text) in entries)
            {
                using var writer = new StreamWriter(archive.CreateEntry(name).Open());

                writer.Write(text);
            }
        }

        return stream.ToArray();
    }
}
