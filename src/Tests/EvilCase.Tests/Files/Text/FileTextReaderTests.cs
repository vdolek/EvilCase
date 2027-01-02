using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.Business.Files;
using EvilBrains.EvilCase.Business.Files.Text;
using EvilBrains.EvilCase.Domain.Files;
using EvilBrains.EvilCase.Tests.Data;
using Microsoft.EntityFrameworkCore;
using UglyToad.PdfPig.Writer;

namespace EvilBrains.EvilCase.Tests.Files.Text;

public class FileTextReaderTests : FileTextFixture
{
    [Test]
    public async Task PagesCutTheTextInOrderWithoutGapOrOverlap()
    {
        // The last character of the first page takes two UTF-16 units; a cut between them would break it.
        var first = new string('a', FileLimits.TextPageLength - 1) + "\U0001F4C4";
        var second = new string('b', FileLimits.TextPageLength);
        var file = await this.Upload("dlouhy.txt", first + second + "c");
        await this.RunWorker();

        FileTextPage[] pages = [await this.Read(file.FileId), await this.Read(file.FileId, page: 2), await this.Read(file.FileId, page: 3)];

        using (Assert.EnterMultipleScope())
        {
            Assert.That(pages.Select(static page => page.Text), Is.EqualTo([first, second, "c"]));
            Assert.That(pages.Select(static page => page.PageCount), Is.All.EqualTo(3));
            Assert.That(pages[0].TextVersion?.Length, Is.EqualTo((2 * FileLimits.TextPageLength) + 1), "the length counts whole characters");
        }
    }

    [TestCase(1, 1)]
    [TestCase(FileLimits.TextPageLength, 1)]
    [TestCase(FileLimits.TextPageLength + 1, 2)]
    [TestCase((3 * FileLimits.TextPageLength) - 1, 3)]
    public void APageHoldsFiftyThousandCharacters(int length, int pageCount)
    {
        Assert.That(FileTextReader.PageCount(length), Is.EqualTo(pageCount));
    }

    [TestCase(0)]
    [TestCase(2)]
    [TestCase(int.MaxValue)]
    public async Task APageOutsideTheTextIsNotFound(int page)
    {
        var file = await this.Upload("zapis.txt", "a");
        await this.RunWorker();

        var result = await this.Reader.ReadFileText(file.FileId, version: null, part: "", textVersion: null, page, CancellationToken.None);

        Assert.That(result.Value, Is.EqualTo(FileTextFailure.PageNotFound));
    }

    [Test]
    public async Task AnUnknownVersionOfTheFileOrOfItsTextIsNotFound()
    {
        var file = await this.Upload("zapis.txt", "a");
        await this.RunWorker();

        var fileVersion = await this.Reader.ReadFileText(file.FileId, version: 2, part: "", textVersion: null, page: 1, CancellationToken.None);
        var textVersion = await this.Reader.ReadFileText(file.FileId, version: null, part: "", textVersion: 2, page: 1, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(fileVersion.Value, Is.EqualTo(FileTextFailure.FileNotFound));
            Assert.That(textVersion.Value, Is.EqualTo(FileTextFailure.TextVersionNotFound));
        }
    }

    [Test]
    public async Task TheTextOfAFileOfAnotherTenantIsNotFound()
    {
        await using var other = await TestTenant.Create();
        var otherFile = await other.AddActFile(await other.AddAct(await other.AddCase(Day), Day), "cizi.txt");

        var result = await this.Reader.ReadFileText(otherFile.Id, version: null, part: "", textVersion: null, page: 1, CancellationToken.None);

        Assert.That(result.Value, Is.EqualTo(FileTextFailure.FileNotFound), "a file id alone never reaches another tenant's text");
    }

    [Test]
    public async Task TheFileListMarksAFileWhoseCurrentVersionMissesItsText()
    {
        var files = new FileReader(this.Tenant.Session, this.Blobs);
        await this.Upload("text.txt", "a");
        await this.Upload("sken.png", "a");
        await this.Upload("vadny.docx", "a");
        await this.Upload("nahravka.mp3", "a");

        var waiting = (await files.ListActFiles(this.Act.Id, CancellationToken.None))!.Items;
        await this.RunWorker();
        var done = (await files.ListActFiles(this.Act.Id, CancellationToken.None))!.Items;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(waiting.Select(static file => file.IsTextMissing), Is.All.False, "a text that waits is not missing");
            Assert.That(
                done.Where(static file => file.IsTextMissing).Select(static file => file.FileName),
                Is.EqualTo(["sken.png", "vadny.docx"]),
                "a format without a text misses none");
        }
    }

    [Test]
    public async Task APdfFromBeforeTextsWereStoredTellsItsPages()
    {
        using var document = new PdfDocumentBuilder();
        document.AddPage(600, 800);
        document.AddPage(600, 800);
        var content = document.Build();
        var file = await this.Tenant.AddActFile(this.Act, "stary.pdf", content.Length);
        var path = await this.Tenant.Context.FileVersions
            .Where(version => version.FileAssetId == file.Id)
            .Select(static version => version.StoragePath)
            .SingleAsync();
        this.Blobs.Blobs[path] = content;

        Assert.That((await this.Read(file.Id)).PdfPageCount, Is.EqualTo(2), "a text written for it starts from its pages");
    }

    [Test]
    public async Task TheFileListMarksAFileFromBeforeTextsWereStored()
    {
        await this.Tenant.AddActFile(this.Act, "stary.TXT");
        var recording = await this.Tenant.AddActFile(this.Act, "stara.mp3");

        var items = (await new FileReader(this.Tenant.Session, this.Blobs).ListActFiles(this.Act.Id, CancellationToken.None))!.Items;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(items.Where(static file => file.IsTextMissing).Select(static file => file.FileName), Is.EqualTo(["stary.TXT"]), "a format without a text misses none");
            Assert.That((await this.Read(recording.Id)).State, Is.EqualTo(FileTextState.NoText));
        }
    }
}
