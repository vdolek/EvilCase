using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.Business.Files.Text;
using EvilBrains.EvilCase.Domain.Files;
using EvilBrains.EvilCase.Tests.Data;
using EvilBrains.EvilCase.Tests.Formats;
using Microsoft.EntityFrameworkCore;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Writer;

namespace EvilBrains.EvilCase.Tests.Files.Text;

public class FileTextWriterTests : FileTextFixture
{
    [Test]
    public async Task AWrittenTextIsTheCurrentOneAndTheOlderStaysInItsHistory()
    {
        var file = await this.Upload("sken.png", "a");
        await this.RunWorker();
        var colleague = await this.Tenant.AddUser();

        var first = await this.Write(file.FileId, "první");

        using (this.Tenant.EnterAs(colleague.Id))
            await this.Write(file.FileId, "\uFEFFdruhý\r\nřádek", FileTextSource.Api);

        var current = await this.Read(file.FileId);
        var history = UnionAssert.Holds<FileTextVersionListResponse>(await this.Reader.ListFileTextVersions(file.FileId, version: null, part: "", CancellationToken.None)).Items;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(first.IsNew, Is.True);
            Assert.That((current.State, current.Reason, current.Text), Is.EqualTo((FileTextState.Done, (FileTextReason?)null, "druhý\nřádek")));
            Assert.That(
                history.Select(static item => (item.Number, item.Source, item.AuthorEmail)),
                Is.EqualTo([(2, FileTextSource.Api, colleague.Email), (1, FileTextSource.Manual, history[1].AuthorEmail)]));
            Assert.That(history[1].AuthorEmail, Is.Not.EqualTo(colleague.Email));
        }
    }

    [Test]
    public async Task TheSameTextAgainStoresNothing()
    {
        var file = await this.Upload("sken.png", "a");
        await this.Write(file.FileId, "text");

        var again = await this.Write(file.FileId, "text");

        Assert.That((again.IsNew, again.Version.Number), Is.EqualTo((false, 1)));
    }

    [Test]
    public async Task AWrittenTextStopsTheRunUnderWay()
    {
        var file = await this.Upload("zapis.docx", "a");
        await this.Write(file.FileId, "text");

        await this.RunWorker();

        var text = await this.Read(file.FileId);

        Assert.That((text.State, text.Reason, text.Text), Is.EqualTo((FileTextState.Done, (FileTextReason?)null, "text")));
    }

    [Test]
    public async Task ATextIsRefusedWithItsReason()
    {
        var picture = await this.Upload("sken.png", "a");
        var textFile = await this.Upload("zapis.txt", "a");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(await this.Refusal(picture.FileId, "\uFEFF \n"), Is.EqualTo(FileTextWriteFailure.Empty));
            Assert.That(await this.Refusal(picture.FileId, new string('a', FileLimits.MaxTextLength + 1)), Is.EqualTo(FileTextWriteFailure.TooLong));
            Assert.That(await this.Refusal(picture.FileId, "text", version: 2), Is.EqualTo(FileTextWriteFailure.VersionNotCurrent));
            Assert.That(await this.Refusal(picture.FileId, "text", part: "1"), Is.EqualTo(FileTextWriteFailure.PartNotFound));
            Assert.That(await this.Refusal(picture.FileId, "<!-- page 1 -->\ntext"), Is.EqualTo(new FileTextFormProblem(FileTextFormFailure.PageMarkers, 0)), "only a PDF has pages");
            Assert.That(await this.Refusal(textFile.FileId, "text"), Is.EqualTo(FileTextWriteFailure.TextFile), "the text of a text file is its content");
        }
    }

    [Test]
    public async Task TheTextOfAPdfHoldsEveryPageOfIt()
    {
        using var pdf = new PdfDocumentBuilder();
        pdf.AddPage(PageSize.A4);
        pdf.AddPage(PageSize.A4);
        var file = await this.Upload("rozhodnuti.pdf", pdf.Build());

        var refusal = await this.Refusal(file.FileId, "<!-- page 1 -->\njen jedna");
        var written = await this.Write(file.FileId, "<!-- page 1 -->\na\n<!-- page 2 -->\nb");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(refusal, Is.EqualTo(new FileTextFormProblem(FileTextFormFailure.PageMarkers, 2)));
            Assert.That(written.IsNew, Is.True);
            Assert.That((await this.Read(file.FileId)).PdfPageCount, Is.EqualTo(2));
        }
    }

    [Test]
    public async Task ARestoredVersionKeepsTheChoiceOfItsUpload()
    {
        var file = await this.Upload("sken.png", [1], withoutModel: true);
        await this.Upload("sken.png", [2]);

        await this.Writer.RestoreFileVersion(file.FileId, 1, CancellationToken.None);

        var choices = await this.Tenant.Context.FileTexts
            .OrderBy(static text => text.FileVersion!.Number)
            .Select(static text => text.WithoutModel)
            .ToListAsync();

        Assert.That(choices, Is.EqualTo([true, false, true]));
    }

    [Test]
    public async Task ASuppliedTextOfEveryPartLeavesNothingMissing()
    {
        var file = await this.Upload("prilohy.zip", SyntheticZip.Archive(("a.png", [1]), ("b.png", [2])), withoutModel: true);
        var early = await this.Refusal(file.FileId, "text");
        await this.RunWorker();

        var before = await this.Missing();
        await this.Write(file.FileId, "a", part: "1");
        var between = await this.Missing();
        await this.Write(file.FileId, "b", part: "2");
        var after = await this.Missing();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(early, Is.EqualTo(FileTextWriteFailure.NotUnpacked), "the run that lists the parts is not stopped");
            Assert.That(before.Items.Single().Texts.Select(static text => text.Part), Is.EqualTo(["1", "2"]));
            Assert.That(between.Items.Single().Texts.Select(static text => text.Part), Is.EqualTo(["2"]));
            Assert.That(after.Items, Is.Empty);
            Assert.That(await this.Tenant.Context.FileTexts.AllAsync(static text => text.WithoutModel), Is.True, "what the upload said holds for its parts");
        }
    }

    [Test]
    public async Task AFileFromBeforeTextsWereStoredTakesAText()
    {
        var file = await this.Tenant.AddActFile(this.Act, "stary.png");
        var archive = await this.Tenant.AddActFile(this.Act, "stary.zip");

        await this.Write(file.Id, "text");

        using (Assert.EnterMultipleScope())
        {
            Assert.That((await this.Read(file.Id)).Text, Is.EqualTo("text"));
            Assert.That(await this.Refusal(archive.Id, "text"), Is.EqualTo(FileTextWriteFailure.NotUnpacked), "its parts have to be listed first");
        }
    }

    [Test]
    public async Task AnOlderTextIsRestoredAsTheNewestWithItsSource()
    {
        var file = await this.Upload("sken.png", "a");
        await this.Write(file.FileId, "první", FileTextSource.Api);
        await this.Write(file.FileId, "druhý");

        var restored = UnionAssert.Holds<WrittenFileText>(await this.Texts.RestoreFileText(file.FileId, version: null, part: "", textVersion: 1, CancellationToken.None));
        var current = UnionAssert.Holds<WrittenFileText>(await this.Texts.RestoreFileText(file.FileId, version: null, part: "", textVersion: 3, CancellationToken.None));
        var unknown = await this.Texts.RestoreFileText(file.FileId, version: null, part: "", textVersion: 4, CancellationToken.None);
        var outdated = await this.Texts.RestoreFileText(file.FileId, version: 2, part: "", textVersion: 1, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That((restored.IsNew, restored.Version.Number, restored.Version.Source), Is.EqualTo((true, 3, FileTextSource.Api)));
            Assert.That((await this.Read(file.FileId)).Text, Is.EqualTo("první"));
            Assert.That(current.IsNew, Is.False);
            Assert.That(unknown.Value, Is.EqualTo(FileTextWriteFailure.TextVersionNotFound));
            Assert.That(outdated.Value, Is.EqualTo(FileTextWriteFailure.VersionNotCurrent));
        }
    }

    [Test]
    public async Task TheMissingTextsAreListedByPagesAndByCase()
    {
        var old = await this.Tenant.AddActFile(this.Act, "stary.pdf");
        await this.Upload("sken.png", "a");
        await this.Upload("nahravka.mp3", "a");
        var otherCase = await this.Tenant.AddCase(Day, title: "Druhý spis");
        var otherFile = await this.Tenant.AddActFile(await this.Tenant.AddAct(otherCase, Day), "sken.png");
        await this.RunWorker();

        var first = await this.Missing(take: 1);
        var second = await this.Missing(skip: 1, take: 1);
        var ofCase = await this.Missing(caseId: otherCase.Id);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(first.TotalCount, Is.EqualTo(3));
            Assert.That(first.Items.Select(static file => file.FileId), Is.EqualTo([old.Id]), "the oldest upload first");
            Assert.That(first.Items[0].Texts.Select(static text => text.Reason), Is.EqualTo([FileTextReason.UploadedEarlier]));
            Assert.That(second.Items.Select(static file => file.FileName), Is.EqualTo(["sken.png"]));
            Assert.That(ofCase.Items.Select(static file => (file.FileId, file.CaseTitle)), Is.EqualTo([(otherFile.Id, "Druhý spis")]));
        }
    }

    [Test]
    public async Task TheTextOfAFileOfAnotherTenantIsNotWritten()
    {
        await using var other = await TestTenant.Create();
        var otherFile = await other.AddActFile(await other.AddAct(await other.AddCase(Day), Day), "cizi.png");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(await this.Refusal(otherFile.Id, "text"), Is.EqualTo(FileTextWriteFailure.FileNotFound));
            Assert.That((await this.Reader.ListFileTextVersions(otherFile.Id, version: null, part: "", CancellationToken.None)).Value, Is.EqualTo(FileTextFailure.FileNotFound));
            Assert.That((await this.Missing()).Items, Is.Empty);
        }
    }

    private async Task<WrittenFileText> Write(Guid fileId, string text, FileTextSource source = FileTextSource.Manual, string part = "")
    {
        return UnionAssert.Holds<WrittenFileText>(await this.Texts.WriteFileText(fileId, version: null, part, text, source, CancellationToken.None));
    }

    private async Task<object?> Refusal(Guid fileId, string text, int? version = null, string part = "")
    {
        return (await this.Texts.WriteFileText(fileId, version, part, text, FileTextSource.Manual, CancellationToken.None)).Value;
    }

    private async Task<MissingFileTextListResponse> Missing(int skip = 0, int take = 100, Guid? caseId = null)
    {
        return await this.Reader.ListMissingFileTexts(new MissingFileTextListRequest { Skip = skip, Take = take, CaseId = caseId }, CancellationToken.None);
    }
}
