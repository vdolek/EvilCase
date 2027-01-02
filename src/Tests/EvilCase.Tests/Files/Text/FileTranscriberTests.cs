using EvilBrains.EvilCase.Ai;
using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.Business.Files;
using EvilBrains.EvilCase.Business.Files.Text;
using EvilBrains.EvilCase.Data.Entities;
using EvilBrains.EvilCase.Domain.Ai;
using EvilBrains.EvilCase.Domain.Files;
using EvilBrains.EvilCase.Tests.Ai;
using ImageMagick;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;

namespace EvilBrains.EvilCase.Tests.Files.Text;

public class FileTranscriberTests : FileTextFixture
{
    [Test]
    public async Task EveryPageOfAPdfIsTranscribedOnceAndStandsUnderItsMarker()
    {
        await this.SwitchOnAi();
        var file = await this.Upload("rozhodnuti.pdf", Pdf(6));
        await this.RunWorker();

        var text = await this.Read(file.FileId);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(text.Text, Is.EqualTo(string.Join("\n\n", Enumerable.Range(1, 6).Select(static page => string.Create(CultureInfo.InvariantCulture, $"<!-- page {page} -->\n\ntext {page}")))));
            Assert.That((text.State, text.PdfPageCount), Is.EqualTo((FileTextState.Done, 6)));
            Assert.That((text.TextVersion!.Source, text.TextVersion.Model), Is.EqualTo((FileTextSource.Model, "Strong")));
            Assert.That(this.Model.Pages, Is.EqualTo(Enumerable.Range(1, 6)), "a page is paid for once");
        }
    }

    [Test]
    public async Task AnImageIsTranscribedWithoutAMarker()
    {
        await this.SwitchOnAi();
        var file = await this.Upload("sken.png", Png());
        await this.RunWorker();

        Assert.That((await this.Read(file.FileId)).Text, Is.EqualTo("text 1"));
    }

    [Test]
    public async Task ThePageStandsAloneInTheUserMessageAndTheModelHasNoTools()
    {
        IReadOnlyList<ChatMessage> request = [];

        this.Model.Answer = (_, messages) =>
        {
            request = messages;
            return PageModel.Text("text");
        };

        await this.SwitchOnAi();
        await this.Upload("sken.png", Png());
        await this.RunWorker();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(this.Model.LastOptions!.Tools, Is.Null.Or.Empty, "a text in the document would have tools to misuse");
            Assert.That(request.Select(static message => message.Role), Is.EqualTo([ChatRole.System, ChatRole.User]));
            Assert.That(request[0].Text, Is.EqualTo(PageTranscription.Prompt));
            Assert.That(request[1].Contents, Has.Count.EqualTo(1).And.All.InstanceOf<DataContent>());
        }
    }

    [Test]
    public async Task AnUploadWithoutAModelCallsNone()
    {
        await this.SwitchOnAi();
        var file = await this.Upload("sken.png", Png(), withoutModel: true);
        await this.RunWorker();

        var text = await this.Read(file.FileId);

        Assert.That((text.State, text.Reason, this.Model.Pages.Count), Is.EqualTo((FileTextState.NotTranscribed, FileTextReason.WithoutModel, 0)));
    }

    [TestCase(51, FileTextReason.LongPdf)]
    [TestCase(501, FileTextReason.TooManyPages)]
    public async Task ALongPdfIsNotTranscribedOnItsOwn(int pages, FileTextReason reason)
    {
        await this.SwitchOnAi();
        var file = await this.Upload("spis.pdf", Pdf(pages));
        await this.RunWorker();

        var text = await this.Read(file.FileId);

        Assert.That((text.State, text.Reason, text.PdfPageCount, this.Model.Pages.Count), Is.EqualTo((FileTextState.NotTranscribed, reason, pages, 0)));
    }

    [Test]
    public async Task ALongPdfIsTranscribedOnRequestUpToTheLimit()
    {
        await this.SwitchOnAi();
        var longFile = await this.Upload("spis.pdf", Pdf(51));
        var tooLongFile = await this.Upload("archiv.pdf", Pdf(501));
        await this.RunWorker();

        var longOutcome = await this.Request(longFile);
        var tooLongOutcome = await this.Request(tooLongFile);
        await this.RunWorker();

        using (Assert.EnterMultipleScope())
        {
            Assert.That((longOutcome, tooLongOutcome), Is.EqualTo((FileTextRequestOutcome.Queued, FileTextRequestOutcome.TooManyPages)));
            Assert.That((await this.Read(longFile.FileId)).State, Is.EqualTo(FileTextState.Done));
            Assert.That(this.Model.Pages, Has.Count.EqualTo(51));
        }
    }

    [Test]
    public async Task TheSettingsChooseTheModelAndARequestCanNameTheOther()
    {
        await this.SwitchOnAi(AiModelTier.Fast);
        var file = await this.Upload("sken.png", Png());
        await this.RunWorker();
        var first = await this.Read(file.FileId);

        this.Model.Answer = static (_, _) => PageModel.Text("better");
        await this.Request(file, AiModelTier.Strong);
        await this.RunWorker();
        var second = await this.Read(file.FileId);

        Assert.That((first.TextVersion!.Model, second.TextVersion!.Model, second.TextVersion.Number), Is.EqualTo(("Fast", "Strong", 2)));
    }

    [Test]
    public async Task ACutOffAnswerGoesOnInTheSameConversation()
    {
        this.Model.Answer = static (_, messages) => messages.Count == 2 ? PageModel.Text("první půl", ChatFinishReason.Length) : PageModel.Text("ka");

        await this.SwitchOnAi();
        var file = await this.Upload("sken.png", Png());
        await this.RunWorker();

        Assert.That((await this.Read(file.FileId)).Text, Is.EqualTo("první půlka"));
    }

    [Test]
    public async Task ARefusedPageIsMarkedAndNotAskedForAgain()
    {
        this.Model.Answer = static (page, _) => page == 2 ? PageModel.Text("", ChatFinishReason.ContentFilter) : PageModel.Text("text");

        await this.SwitchOnAi();
        var file = await this.Upload("rozhodnuti.pdf", Pdf(3));
        await this.RunWorker();

        using (Assert.EnterMultipleScope())
        {
            Assert.That((await this.Read(file.FileId)).Text, Is.EqualTo("<!-- page 1 -->\n\ntext\n\n<!-- page 2 -->\n\n[stranu se nepodařilo přepsat]\n\n<!-- page 3 -->\n\ntext"));
            Assert.That(this.Model.Pages, Is.EqualTo([1, 2, 3]));
            Assert.That((await this.Tenant.Context.FileAssets.AsListItems().SingleAsync()).IsTextMissing, Is.True, "a missing page is a missing text");
        }
    }

    [Test]
    public async Task ARefusedImageHasNoText()
    {
        this.Model.Answer = static (_, _) => PageModel.Text("", ChatFinishReason.ContentFilter);

        await this.SwitchOnAi();
        var file = await this.Upload("sken.png", Png());
        await this.RunWorker();

        var text = await this.Read(file.FileId);

        Assert.That((text.State, text.Reason, this.Model.Pages.Count), Is.EqualTo((FileTextState.Unreadable, FileTextReason.NotTranscribable, 1)));
    }

    [Test]
    public async Task AFailureThatCanPassRepeatsOnlyThePageThatFailed()
    {
        var failures = 2;

        this.Model.Answer = (page, _) => page == 2 && failures-- > 0 ? throw Failure(AiProviderFailure.Unavailable) : PageModel.Text("text");

        await this.SwitchOnAi();
        var file = await this.Upload("rozhodnuti.pdf", Pdf(3));
        await this.RunWorker();
        var waiting = await this.Read(file.FileId);

        this.Time.Advance(TimeSpan.FromMinutes(2));
        await this.RunWorker();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(waiting.State, Is.EqualTo(FileTextState.Pending));
            Assert.That((await this.Read(file.FileId)).State, Is.EqualTo(FileTextState.Done));
            Assert.That(this.Model.Pages, Is.EqualTo([1, 2, 2, 2, 3]));
        }
    }

    [TestCase(1, FileTextState.Done, null)]
    [TestCase(0, FileTextState.Unreadable, FileTextReason.RepeatedFailure)]
    public async Task AfterTheLastAttemptThePagesThereAreMakeTheText(int readable, FileTextState state, FileTextReason? reason)
    {
        this.Model.Answer = (page, _) => page > readable ? throw Failure(AiProviderFailure.Unavailable) : PageModel.Text("text");

        await this.SwitchOnAi();
        var file = await this.Upload("rozhodnuti.pdf", Pdf(2));

        for (var attempt = 0; attempt <= TestFileTextSettings.Default.Value.MaxAttempts; attempt++)
        {
            await this.RunWorker();
            this.Time.Advance(TimeSpan.FromHours(2));
        }

        var text = await this.Read(file.FileId);

        Assert.That((text.State, text.Reason), Is.EqualTo((state, reason)));
    }

    [Test]
    public async Task ASpentProviderAccountStopsTheQueueUntilTheSettingsChange()
    {
        this.Model.Answer = static (_, _) => throw Failure(AiProviderFailure.SpendLimitReached);

        await this.SwitchOnAi();
        var first = await this.Upload("a.png", Png());
        var second = await this.Upload("b.png", Png());
        await this.RunWorker();
        this.Time.Advance(TimeSpan.FromMinutes(30));
        await this.RunWorker();
        var asked = this.Model.Pages.Count;

        this.Model.Answer = static (_, _) => PageModel.Text("text");
        await this.Queue.ResumeTranscriptions(CancellationToken.None);
        await this.RunWorker();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(asked, Is.EqualTo(1), "every other file would meet the same answer");
            Assert.That((await this.Read(first.FileId)).State, Is.EqualTo(FileTextState.Done));
            Assert.That((await this.Read(second.FileId)).State, Is.EqualTo(FileTextState.Done));
        }
    }

    [Test]
    public async Task AtTheCapAFileWaitsAndGoesOnAboveIt()
    {
        // The database stamps the usage with its own clock.
        this.Time.Advance(DateTime.UtcNow - this.Time.GetUtcNow().UtcDateTime);
        await this.SwitchOnAi();

        this.Tenant.Context.AiUsages.Add(new AiUsage
        {
            Purpose = AiPurpose.FileTranscription,
            Provider = AiProvider.Anthropic,
            Model = TestAiOffer.Strong,
            InputTokens = 1,
            CacheReadTokens = 0,
            CacheWriteTokens = 0,
            OutputTokens = 1,
            Cost = 50,
        });

        await this.Tenant.Context.SaveChangesAsync();

        var file = await this.Upload("sken.png", Png());

        for (var attempt = 0; attempt < 10; attempt++)
        {
            await this.RunWorker();
            this.Time.Advance(TimeSpan.FromMinutes(5));
        }

        var waiting = (await this.Read(file.FileId)).State;
        var asked = this.Model.Pages.Count;

        await this.Tenant.Context.TenantAiSettings.ExecuteUpdateAsync(static setters => setters.SetProperty(static row => row.MonthlyCap, 100));
        await this.RunWorker();

        using (Assert.EnterMultipleScope())
        {
            Assert.That((waiting, asked), Is.EqualTo((FileTextState.Pending, 0)), "waiting at the cap is no failed attempt");
            Assert.That((await this.Read(file.FileId)).State, Is.EqualTo(FileTextState.Done));
        }
    }

    [Test]
    public async Task APageMadeAgainReplacesOnlyItself()
    {
        await this.SwitchOnAi();
        var file = await this.Upload("rozhodnuti.pdf", Pdf(3));
        await this.RunWorker();
        await this.Texts.WriteFileText(file.FileId, version: null, part: "", "<!-- page 1 -->\nupraveno\n\n<!-- page 2 -->\nšpatně\n\n<!-- page 3 -->\nupraveno", FileTextSource.Manual, CancellationToken.None);
        this.Model.Forget();

        await this.Request(file, AiModelTier.Fast, page: 2);
        await this.RunWorker();

        var text = await this.Read(file.FileId);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(text.Text, Is.EqualTo("<!-- page 1 -->\nupraveno\n\n<!-- page 2 -->\n\ntext 2\n\n<!-- page 3 -->\nupraveno"));
            Assert.That((text.TextVersion!.Number, text.TextVersion.Model), Is.EqualTo((3, "Fast")));
            Assert.That(this.Model.Pages, Is.EqualTo([2]));
        }
    }

    [Test]
    public async Task APageThatFailsAgainLeavesItsText()
    {
        await this.SwitchOnAi();
        var file = await this.Upload("rozhodnuti.pdf", Pdf(2));
        await this.RunWorker();
        this.Model.Answer = static (_, _) => PageModel.Text("", ChatFinishReason.ContentFilter);

        await this.Request(file, page: 2);
        await this.RunWorker();

        var text = await this.Read(file.FileId);

        Assert.That((text.State, text.Reason, text.TextVersion!.Number), Is.EqualTo((FileTextState.Done, FileTextReason.NotTranscribable, 1)));
    }

    [TestCase("rozhodnuti.pdf", 0)]
    [TestCase("rozhodnuti.pdf", 3)]
    [TestCase("sken.png", 1)]
    public async Task OnlyAPageOfAPdfIsMadeAgainAlone(string fileName, int page)
    {
        await this.SwitchOnAi();
        var file = await this.Upload(fileName, fileName.EndsWith("pdf", StringComparison.Ordinal) ? Pdf(2) : Png());
        await this.RunWorker();

        Assert.That(await this.Request(file, page: page), Is.EqualTo(FileTextRequestOutcome.PageNotFound));
    }

    [Test]
    public async Task WithTheAssistantOffARequestIsRefused()
    {
        var file = await this.Upload("sken.png", Png());
        await this.RunWorker();

        Assert.That(await this.Request(file), Is.EqualTo(FileTextRequestOutcome.AiDisabled));
    }

    [Test]
    public async Task TheSameRequestAgainKeepsThePagesThereAre()
    {
        await this.SwitchOnAi();
        var file = await this.Upload("rozhodnuti.pdf", Pdf(6));
        await this.Worker.ProcessNext(FileTextWork.Conversion, CancellationToken.None);
        await this.Worker.ProcessNext(FileTextWork.Transcription, CancellationToken.None);

        await this.Request(file);
        await this.RunWorker();

        Assert.That(this.Model.Pages, Is.EqualTo(Enumerable.Range(1, 6)));
    }

    [Test]
    public async Task AnotherRequestDoesNotStopTheOneUnderWay()
    {
        await this.SwitchOnAi();
        var file = await this.Upload("rozhodnuti.pdf", Pdf(3));
        await this.RunWorker();
        this.Model.Forget();

        var first = await this.Request(file, page: 2);
        var second = await this.Request(file, page: 3);
        await this.RunWorker();

        using (Assert.EnterMultipleScope())
        {
            Assert.That((first, second), Is.EqualTo((FileTextRequestOutcome.Queued, FileTextRequestOutcome.Running)));
            Assert.That(this.Model.Pages, Is.EqualTo([2]));
        }
    }

    [Test]
    public async Task PagesPaidForOutliveTheAssistantSwitchedOff()
    {
        await this.SwitchOnAi();
        var file = await this.Upload("rozhodnuti.pdf", Pdf(6));
        await this.Worker.ProcessNext(FileTextWork.Conversion, CancellationToken.None);
        await this.Worker.ProcessNext(FileTextWork.Transcription, CancellationToken.None);

        await this.SwitchAi(isEnabled: false);
        await this.RunWorker();
        var stopped = await this.Read(file.FileId);

        await this.SwitchAi(isEnabled: true);
        await this.Request(file);
        await this.RunWorker();

        using (Assert.EnterMultipleScope())
        {
            Assert.That((stopped.State, stopped.Reason), Is.EqualTo((FileTextState.NotTranscribed, FileTextReason.AiDisabled)));
            Assert.That((await this.Read(file.FileId)).State, Is.EqualTo(FileTextState.Done));
            Assert.That(this.Model.Pages, Is.EqualTo(Enumerable.Range(1, 6)));
        }
    }

    [Test]
    public async Task AnUnexpectedErrorOnOnePageKeepsThePagesBesideIt()
    {
        var failures = 1;

        this.Model.Answer = (page, _) => page == 2 && failures-- > 0 ? throw new InvalidOperationException() : PageModel.Text("text");

        await this.SwitchOnAi();
        await this.Upload("rozhodnuti.pdf", Pdf(3));
        await this.RunWorker();

        Assert.That(this.Model.Pages, Is.EqualTo([1, 2, 2, 3]));
    }

    [Test]
    public async Task ATranscriptionThatGivesUpLeavesAWholeText()
    {
        await this.SwitchOnAi();
        var file = await this.Upload("rozhodnuti.pdf", Pdf(2));
        await this.RunWorker();

        this.Model.Answer = static (page, _) => page == 2 ? throw Failure(AiProviderFailure.Unavailable) : PageModel.Text("better");
        await this.Request(file);

        for (var attempt = 0; attempt <= TestFileTextSettings.Default.Value.MaxAttempts; attempt++)
        {
            await this.RunWorker();
            this.Time.Advance(TimeSpan.FromHours(2));
        }

        var text = await this.Read(file.FileId);

        Assert.That((text.State, text.Reason, text.TextVersion!.Number), Is.EqualTo((FileTextState.Done, FileTextReason.RepeatedFailure, 1)));
    }

    [Test]
    public async Task AModelTheProviderDoesNotHaveIsNoFaultOfThePage()
    {
        this.Model.Answer = static (_, _) => throw Failure(AiProviderFailure.ModelNotFound);

        await this.SwitchOnAi();
        var file = await this.Upload("sken.png", Png());
        await this.RunWorker();

        var text = await this.Read(file.FileId);

        Assert.That((text.State, text.Reason), Is.EqualTo((FileTextState.NotTranscribed, FileTextReason.ModelUnavailable)));
    }

    private static AiProviderException Failure(AiProviderFailure failure)
    {
        return new(failure, new InvalidOperationException());
    }

    private async Task SwitchAi(bool isEnabled)
    {
        await this.Tenant.Context.TenantAiSettings.ExecuteUpdateAsync(setters => setters.SetProperty(static row => row.IsEnabled, isEnabled));
    }

    private async Task<FileTextRequestOutcome> Request(FileListItem file, AiModelTier? model = null, int? page = null)
    {
        return await this.Texts.RequestFileText(file.FileId, part: "", model, page, CancellationToken.None);
    }

    /// <summary>
    /// Each page carries its number, which <see cref="PageModel"/> reads.
    /// </summary>
    private static byte[] Pdf(int pages)
    {
        using var document = new PdfDocumentBuilder();
        var font = document.AddStandard14Font(Standard14Font.Helvetica);

        for (var page = 1; page <= pages; page++)
            document.AddPage(600, 800).AddText(page.ToString(CultureInfo.InvariantCulture), 20, new PdfPoint(100, 400), font);

        return document.Build();
    }

    private static byte[] Png()
    {
        using var image = new MagickImage(MagickColors.White, 20, 20);

        return image.ToByteArray(MagickFormat.Png);
    }
}
