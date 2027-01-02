using System.Text;
using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.Business.Files;
using EvilBrains.EvilCase.Business.Files.Text;
using EvilBrains.EvilCase.Domain.Files;
using EvilBrains.EvilCase.Tests.Data;
using EvilBrains.EvilCase.Tests.Formats;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilCase.Tests.Files.Text;

public class FilePartTests : FileTextFixture
{
    [Test]
    public async Task EveryFileInsideGetsItsOwnTextUpToThreeLevels()
    {
        var third = SyntheticZip.Archive(("ctvrta.txt", "d"u8.ToArray()));
        var second = SyntheticZip.Archive(("treti.txt", "c"u8.ToArray()), ("treti.zip", third));
        var first = SyntheticZip.Archive(("druha.txt", "b"u8.ToArray()), ("druha.zip", second));
        var file = await this.Upload("zprava.zfo", SyntheticZfo.Message(("sken.png", [1]), ("prvni.zip", first)));

        var before = await this.List(file.FileId);
        await this.RunWorker();
        var after = await this.List(file.FileId);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(before.IsUnpacked, Is.False, "more parts come");
            Assert.That(after.IsUnpacked, Is.True);
            Assert.That(
                after.Items.Select(static item => (item.Part, item.Name)),
                Is.EqualTo([("", "zprava.zfo"), ("1", "sken.png"), ("2", "prvni.zip"), ("2/1", "druha.txt"), ("2/2", "druha.zip"), ("2/2/1", "treti.txt"), ("2/2/2", "treti.zip")]),
                "a file of the fourth level is no part");
            Assert.That(after.Items.Single(static item => string.Equals(item.Part, "2/2/2", StringComparison.Ordinal)).LeftOutParts, Is.EqualTo(1), "what is not unpacked is said");
            Assert.That(after.Items.Single(static item => string.Equals(item.Part, "1", StringComparison.Ordinal)).IsTextMissing, Is.True);
            Assert.That((await this.Read(file.FileId, part: "2/2/1")).Text, Is.EqualTo("c"));
        }
    }

    [Test]
    public async Task TheLimitsHoldForAllTheLevelsTogether()
    {
        (string Name, byte[] Content)[] entries = [.. Enumerable.Range(1, 600).Select(static number => (string.Create(CultureInfo.InvariantCulture, $"{number}.bin"), new byte[] { 1 }))];
        var inner = SyntheticZip.Archive(entries);
        var file = await this.Upload("prilohy.zip", SyntheticZip.Archive(("a.zip", inner), ("b.zip", inner)));

        await this.RunWorker();
        var items = (await this.List(file.FileId)).Items;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(items, Has.Count.EqualTo(FileContainer.MaxParts + 1));
            Assert.That(items.Sum(static item => item.LeftOutParts), Is.EqualTo(1202 - FileContainer.MaxParts));
        }
    }

    [Test]
    public async Task AFileOfAnArchiveThatCannotBeReadLeavesTheOthersTheirTexts()
    {
        var archive = SyntheticZip.Archive(("poskozeny.txt", Encoding.UTF8.GetBytes(new string('a', 200))), ("b.txt", "b"u8.ToArray()));

        // The first deflate block, right behind the local header, gets a type that does not exist.
        archive[43] = 0xFF;
        var file = await this.Upload("prilohy.zip", archive);

        await this.RunWorker();
        var items = (await this.List(file.FileId)).Items;

        Assert.That(items.Select(static item => item.State), Is.EqualTo([FileTextState.Done, FileTextState.Unreadable, FileTextState.Done]));
    }

    [Test]
    public async Task AContainerReadAgainAddsNoPartTwice()
    {
        var file = await this.Upload("prilohy.zip", SyntheticZip.Archive(("a.txt", "a"u8.ToArray())));
        await this.RunWorker();

        await this.Texts.RequestFileText(file.FileId, part: "", model: null, page: null, CancellationToken.None);
        await this.RunWorker();

        Assert.That((await this.List(file.FileId)).Items, Has.Count.EqualTo(2));
    }

    [Test]
    public async Task AWrongNameOfTheFileTakesThePartsOnlyUntilItIsCorrected()
    {
        var file = await this.Upload("prilohy.zip", SyntheticZip.Archive(("b.zip", SyntheticZip.Archive(("a.txt", "a"u8.ToArray())))));
        await this.Worker.ProcessNext(FileTextWork.Conversion, CancellationToken.None);
        await this.Writer.RenameFile(file.FileId, "prilohy.bak", CancellationToken.None);
        await this.RunWorker();

        await this.Writer.RenameFile(file.FileId, "prilohy.zip", CancellationToken.None);
        await this.RunWorker();

        Assert.That((await this.Read(file.FileId, part: "1/1")).Text, Is.EqualTo("a"));
    }

    [Test]
    public async Task APartWithoutATextFormatMissesNothing()
    {
        var file = await this.Upload("prilohy.zip", SyntheticZip.Archive(("zaznam.mp4", new byte[FileLimits.MaxReadBytes + 1])));
        await this.RunWorker();

        Assert.That((await this.Read(file.FileId, part: "1")).State, Is.EqualTo(FileTextState.NoText));
    }

    [Test]
    public async Task ANameTheDatabaseDoesNotTakeIsCleaned()
    {
        const string eml = "Content-Type: application/pdf\nContent-Disposition: attachment; filename*=utf-8''a%00b.pdf\n\nabcd\n";
        var file = await this.Upload("zprava.eml", eml);
        await this.RunWorker();

        Assert.That((await this.List(file.FileId)).Items.Select(static item => item.Name), Is.EqualTo(["zprava.eml", "a_b.pdf"]));
    }

    [Test]
    public async Task APartIsRequestedByItsPath()
    {
        var file = await this.Upload("prilohy.zip", SyntheticZip.Archive(("a.txt", "a"u8.ToArray())));
        await this.RunWorker();

        var queued = await this.Texts.RequestFileText(file.FileId, part: "1", model: null, page: null, CancellationToken.None);
        var unknown = await this.Texts.RequestFileText(file.FileId, part: "2", model: null, page: null, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(queued, Is.EqualTo(FileTextRequestOutcome.Queued));
            Assert.That(unknown, Is.EqualTo(FileTextRequestOutcome.PartNotFound));
            Assert.That((await this.Read(file.FileId, part: "1")).State, Is.EqualTo(FileTextState.Pending));
            Assert.That((await this.Read(file.FileId)).State, Is.EqualTo(FileTextState.Done), "the other texts stay");
        }
    }

    [Test]
    public async Task AVersionWithTheContentOfAnOlderOneTakesOverItsParts()
    {
        var file = await this.Upload("prilohy.zip", SyntheticZip.Archive(("a.txt", "a"u8.ToArray())));
        await this.RunWorker();
        await this.Upload("prilohy.zip", SyntheticZip.Archive(("b.txt", "b"u8.ToArray())));

        await this.Writer.RestoreFileVersion(file.FileId, 1, CancellationToken.None);

        Assert.That((await this.Read(file.FileId, part: "1")).Text, Is.EqualTo("a"));
    }

    [Test]
    public async Task AContainerGoesBeforeTheTextsThatWaitLonger()
    {
        await this.Upload("zapis.txt", "a");
        this.Time.Advance(TimeSpan.FromMinutes(1));
        var container = await this.Upload("prilohy.zip", SyntheticZip.Archive(("a.txt", "a"u8.ToArray())));

        // Another test may have left containers in the queue.
        do
            await this.Worker.ProcessNext(FileTextWork.Conversion, CancellationToken.None);
        while (!(await this.List(container.FileId)).IsUnpacked);

        Assert.That((await this.Tenant.Context.FileTexts.SingleAsync(static text => text.Part == "" && !text.IsContainer)).State, Is.EqualTo(FileTextState.Pending));
    }

    [Test]
    public async Task TheContentOfAListedPartIsOpened()
    {
        var archive = SyntheticZip.Archive(("slozka/a.txt", "a"u8.ToArray()));
        var file = await this.Upload("zprava.zfo", SyntheticZfo.Message(("prilohy.zip", archive)));
        await this.RunWorker();
        var files = new FileReader(this.Tenant.Session, this.Blobs);

        var download = await files.OpenFilePart(file.FileId, version: null, "1/1", CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(download?.FileName, Is.EqualTo("a.txt"));
            Assert.That(download?.Content, Has.Length.EqualTo(1));
            Assert.That(await files.OpenFilePart(file.FileId, version: null, "1/2", CancellationToken.None), Is.Null);
            Assert.That(await files.OpenFilePart(file.FileId, version: null, "../1", CancellationToken.None), Is.Null);
        }
    }

    [Test]
    public async Task ThePartsOfAFileOfAnotherTenantAreNotFound()
    {
        var file = await this.Upload("prilohy.zip", SyntheticZip.Archive(("a.txt", "a"u8.ToArray())));
        await this.RunWorker();

        await using var other = await TestTenant.Create();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(await new FileTextReader(other.Session, this.Blobs, this.Gateway).ListFileTexts(file.FileId, version: null, CancellationToken.None), Is.Null);
            Assert.That(await new FileReader(other.Session, this.Blobs).OpenFilePart(file.FileId, version: null, "1", CancellationToken.None), Is.Null);
        }
    }

    private async Task<FileTextListResponse> List(Guid fileId)
    {
        return (await this.Reader.ListFileTexts(fileId, version: null, CancellationToken.None))!;
    }
}
