using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.Business.Files.Text;
using EvilBrains.EvilCase.Domain.Files;
using EvilBrains.EvilCase.Tests.Data;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilCase.Tests.Files.Text;

public class FileTextQueueTests : FileTextFixture
{
    [Test]
    public async Task AnUploadedFileWaitsAndTheWorkerStoresItsText()
    {
        var file = await this.Upload("zapis.txt", "První řádek");

        var waiting = await this.Read(file.FileId);
        await this.RunWorker();
        var done = await this.Read(file.FileId);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(waiting.State, Is.EqualTo(FileTextState.Pending), "the upload does not wait for the text");
            Assert.That(waiting.Text, Is.Null);
            Assert.That(done.State, Is.EqualTo(FileTextState.Done));
            Assert.That(done.Text, Is.EqualTo("První řádek"));
            Assert.That(done.TextVersion, Has.Property(nameof(FileTextVersionItem.Number)).EqualTo(1).And.Property(nameof(FileTextVersionItem.Source)).EqualTo(FileTextSource.File));
        }
    }

    [Test]
    public async Task TheTextIsStoredAsTheUserWhoUploaded()
    {
        var colleague = await this.Tenant.AddUser();

        using (this.Tenant.EnterAs(colleague.Id))
        {
            var file = await this.Upload("zapis.txt", "a");
            await this.RunWorker();

            Assert.That((await this.Read(file.FileId)).TextVersion?.AuthorEmail, Is.EqualTo(colleague.Email), "the work runs as the user who started it");
        }
    }

    [Test]
    public async Task EveryVersionHasItsOwnText()
    {
        var file = await this.Upload("zapis.txt", "první");
        await this.Upload("zapis.txt", "druhá");
        await this.RunWorker();

        using (Assert.EnterMultipleScope())
        {
            Assert.That((await this.Read(file.FileId)).Text, Is.EqualTo("druhá"));
            Assert.That((await this.Read(file.FileId, version: 1)).Text, Is.EqualTo("první"), "an older version keeps its text");
        }
    }

    [Test]
    public async Task AVersionWithTheContentOfAnOlderOneTakesOverItsCurrentText()
    {
        var file = await this.Upload("zapis.txt", "první");
        await this.RunWorker();
        await this.Upload("zapis.txt", "druhá");

        await this.Writer.RestoreFileVersion(file.FileId, 1, CancellationToken.None);

        var restored = await this.Read(file.FileId);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(restored.Version, Is.EqualTo(3));
            Assert.That(restored.State, Is.EqualTo(FileTextState.Done), "a text there already is not made again");
            Assert.That(restored.Text, Is.EqualTo("první"));
        }
    }

    [Test]
    public async Task ADeletedVersionTakesItsTextAlong()
    {
        var file = await this.Upload("zapis.txt", "první");
        await this.Upload("zapis.txt", "druhá");
        await this.RunWorker();

        await this.Writer.DeleteFile(file.FileId, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(await this.Tenant.Context.FileTexts.CountAsync(), Is.Zero);
            Assert.That(await this.Tenant.Context.FileTextVersions.CountAsync(), Is.Zero);
        }
    }

    [TestCase("smlouva.docx", FileTextState.Unreadable, FileTextReason.Damaged)]
    [TestCase("sesit.xlsx", FileTextState.Unreadable, FileTextReason.Damaged)]
    [TestCase("rozhodnuti.pdf", FileTextState.Unreadable, FileTextReason.Damaged)]
    [TestCase("sken.png", FileTextState.NotTranscribed, FileTextReason.AiDisabled)]
    [TestCase("nahravka.mp3", FileTextState.NoText, null)]
    public async Task AFileWithoutATextSaysWhy(string fileName, FileTextState state, FileTextReason? reason)
    {
        var file = await this.Upload(fileName, "obsah");
        await this.RunWorker();

        var text = await this.Read(file.FileId);

        Assert.That((text.State, text.Reason, text.Text), Is.EqualTo((state, reason, (string?)null)));
    }

    [Test]
    public async Task AnEmptyDocumentHasNoText()
    {
        var file = await this.Upload("prazdny.txt", " \n");
        await this.RunWorker();

        Assert.That((await this.Read(file.FileId)).State, Is.EqualTo(FileTextState.NoText));
    }

    [Test]
    public async Task AFailureThatCanPassIsTriedAgainAndGivenUpAfterTheLastAttempt()
    {
        var file = await this.Upload("zapis.txt", "a");
        this.Blobs.IsBroken = true;

        for (var attempt = 1; attempt < TestFileTextSettings.Default.Value.MaxAttempts; attempt++)
        {
            await this.RunWorker();
            this.Time.Advance(TimeSpan.FromHours(1));
        }

        var waiting = await this.Read(file.FileId);
        await this.RunWorker();
        var failed = await this.Read(file.FileId);

        this.Blobs.IsBroken = false;
        await this.Texts.RequestFileText(file.FileId, part: "", model: null, page: null, CancellationToken.None);
        await this.RunWorker();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(waiting.State, Is.EqualTo(FileTextState.Pending));
            Assert.That((failed.State, failed.Reason), Is.EqualTo((FileTextState.Unreadable, FileTextReason.RepeatedFailure)));
            Assert.That((await this.Read(file.FileId)).Text, Is.EqualTo("a"), "a request starts over with every attempt");
        }
    }

    [Test]
    public async Task AFailedAttemptIsNotTakenAgainAtOnce()
    {
        await this.Upload("zapis.txt", "a");
        this.Blobs.IsBroken = true;

        await this.RunWorker();

        var attempts = await this.Tenant.Context.FileTexts.Select(static text => text.Attempts).SingleAsync();

        Assert.That(attempts, Is.EqualTo(1), "the worker that found the queue empty tried the row once");
    }

    [Test]
    public async Task AnInterruptedRunIsTakenAgainAfterItsLease()
    {
        var file = await this.Upload("zapis.txt", "a");
        var queue = new FileTextQueue(this.Tenant.Session, new FileTextSignal(TestFileTextSettings.Default), this.Tenant.UserContext, this.Time);
        await this.TakeOwn(queue);

        await this.RunWorker();
        var held = await this.Read(file.FileId);

        this.Time.Advance(FileTextQueue.Lease);
        await this.RunWorker();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(held.State, Is.EqualTo(FileTextState.Pending), "a row another run holds is not taken");
            Assert.That((await this.Read(file.FileId)).State, Is.EqualTo(FileTextState.Done));
        }
    }

    [Test]
    public async Task ARunWhoseTextWasRequestedAgainMeanwhileStoresNothing()
    {
        var file = await this.Upload("zapis.txt", "a");
        var taken = await this.TakeOwn(new FileTextQueue(this.Tenant.Session, new FileTextSignal(TestFileTextSettings.Default), this.Tenant.UserContext, this.Time));

        await this.Texts.RequestFileText(file.FileId, part: "", model: null, page: null, CancellationToken.None);
        await new TransactionalDbSession(this.Tenant.Context).EndRun(taken, FileTextOutcome.Done("starší běh"), this.Time.GetUtcNow().UtcDateTime, CancellationToken.None);

        Assert.That((await this.Read(file.FileId)).State, Is.EqualTo(FileTextState.Pending), "the later run makes the text");
    }

    [Test]
    public async Task AFileFromBeforeTextsWereStoredGetsItsTextOnRequest()
    {
        var file = await this.Upload("zapis.txt", "a");
        await this.Tenant.Context.FileTexts.ExecuteDeleteAsync();

        var before = await this.Read(file.FileId);
        var outcome = await this.Texts.RequestFileText(file.FileId, part: "", model: null, page: null, CancellationToken.None);
        await this.RunWorker();

        using (Assert.EnterMultipleScope())
        {
            Assert.That((before.State, before.Reason), Is.EqualTo((FileTextState.NotTranscribed, FileTextReason.UploadedEarlier)));
            Assert.That(outcome, Is.EqualTo(FileTextRequestOutcome.Queued));
            Assert.That((await this.Read(file.FileId)).Text, Is.EqualTo("a"));
        }
    }

    [Test]
    public async Task ATextMadeAgainToTheSameWordingAddsNoVersion()
    {
        var file = await this.Upload("zapis.txt", "a");
        await this.RunWorker();

        await this.Texts.RequestFileText(file.FileId, part: "", model: null, page: null, CancellationToken.None);
        var waiting = await this.Read(file.FileId);
        await this.RunWorker();

        using (Assert.EnterMultipleScope())
        {
            Assert.That((waiting.State, waiting.Text), Is.EqualTo((FileTextState.Pending, "a")), "the text there is stays until the new one is made");
            Assert.That((await this.Read(file.FileId)).TextVersion?.Number, Is.EqualTo(1));
        }
    }

    [Test]
    public async Task AFailedRunLeavesTheTextThereIsWithItsReason()
    {
        var file = await this.Upload("zapis.txt", "a");
        await this.RunWorker();
        await this.Writer.RenameFile(file.FileId, "zapis.docx", CancellationToken.None);

        await this.Texts.RequestFileText(file.FileId, part: "", model: null, page: null, CancellationToken.None);
        await this.RunWorker();

        var text = await this.Read(file.FileId);

        Assert.That((text.State, text.Reason, text.Text), Is.EqualTo((FileTextState.Done, FileTextReason.Damaged, "a")));
    }

    [Test]
    public async Task ARenameToAnotherFormatMakesTheMissingText()
    {
        var file = await this.Upload("zapis", "a");
        await this.RunWorker();
        var before = await this.Read(file.FileId);

        await this.Writer.RenameFile(file.FileId, "zapis.txt", CancellationToken.None);
        await this.RunWorker();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(before.State, Is.EqualTo(FileTextState.NoText));
            Assert.That((await this.Read(file.FileId)).Text, Is.EqualTo("a"));
        }
    }

    [Test]
    public async Task AFileOfAnotherTenantIsNotRequested()
    {
        await using var other = await TestTenant.Create();
        var otherFile = await other.AddActFile(await other.AddAct(await other.AddCase(Day), Day), "cizi.txt");

        Assert.That(await this.Texts.RequestFileText(otherFile.Id, part: "", model: null, page: null, CancellationToken.None), Is.EqualTo(FileTextRequestOutcome.FileNotFound));
    }

    // Another test may have left rows in the queue; they are held and stay out of the way.
    private async Task<EvilCase.Data.Entities.FileText> TakeOwn(FileTextQueue queue)
    {
        while (await queue.TakeNextFileText(FileTextWork.Conversion, CancellationToken.None) is { } taken)
        {
            if (taken.TenantId == this.Tenant.UserContext.TenantId)
                return taken;
        }

        throw new InvalidOperationException("No text of this tenant waits.");
    }
}
