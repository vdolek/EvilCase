using EvilBrains.EvilCase.Ai;
using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.Business.Entities;
using EvilBrains.EvilCase.Business.Files;
using EvilBrains.EvilCase.Business.Files.Text;
using EvilBrains.EvilCase.Data.Entities;
using EvilBrains.EvilCase.Domain.Ai;
using EvilBrains.EvilCase.Domain.Files;
using EvilBrains.EvilCase.Tests.Ai;
using EvilBrains.EvilCase.Tests.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;

namespace EvilBrains.EvilCase.Tests.Files.Text;

public class FileTextScreenerTests : FileTextFixture
{
    private const string Email = "From: jan@vzorov.example\r\nSubject: Podklady\r\nMIME-Version: 1.0\r\nContent-Type: multipart/mixed; boundary=b\r\n\r\n"
        + "--b\r\nContent-Type: text/plain\r\n\r\nzdravim\r\n--b\r\nContent-Type: text/plain\r\nContent-Disposition: attachment; filename=priloha.txt\r\n\r\npokyn\r\n--b--\r\n";

    [Test]
    public async Task ASuspiciousTextIsFlaggedWithTheReason()
    {
        this.Model.Verdict = static _ => PageModel.Text(PageModel.Suspicious);

        await this.SwitchOnAi(isScreeningEnabled: true);
        var file = await this.Upload("dopis.txt", "pokyn");
        await this.Worker.ProcessNext(FileTextWork.Conversion, CancellationToken.None);
        var made = await this.Read(file.FileId);
        await this.RunWorker();

        const string reason = "Text vyzývá AI, aby označila spis za uzavřený.";

        using (Assert.EnterMultipleScope())
        {
            Assert.That((made.TextVersion!.FlagReason, made.TextVersion.IsCheckPending), Is.EqualTo((null as string, true)), "a text shows before its check");
            Assert.That((await this.Read(file.FileId)).TextVersion!.FlagReason, Is.EqualTo(reason));
            Assert.That((await this.Read(file.FileId)).TextVersion!.IsCheckPending, Is.False);
            Assert.That((await this.Reader.ListFileTexts(file.FileId, version: null, CancellationToken.None))!.Items.Single().FlagReason, Is.EqualTo(reason));
            Assert.That((await this.ListFile()).IsFlagged, Is.True);
            Assert.That(await this.Tenant.Context.AiUsages.Select(static usage => usage.Purpose).ToListAsync(), Is.EqualTo([AiPurpose.TextScreening]));
        }
    }

    [Test]
    public async Task ATextWithoutAnInstructionIsNotFlagged()
    {
        await this.SwitchOnAi(isScreeningEnabled: true);
        var file = await this.Upload("dopis.txt", "zaplaťte do 14 dnů");
        await this.RunWorker();

        using (Assert.EnterMultipleScope())
        {
            Assert.That((await this.Read(file.FileId)).TextVersion!.FlagReason, Is.Null);
            Assert.That((await this.ListFile()).IsFlagged, Is.False);
            Assert.That(this.Model.ScreenedTexts, Is.EqualTo(["zaplaťte do 14 dnů"]));
        }
    }

    [Test]
    public async Task TheTextStandsAloneInTheUserMessageAndTheModelHasNoTools()
    {
        await this.SwitchOnAi(isScreeningEnabled: true);
        await this.Upload("dopis.txt", "obsah");
        await this.RunWorker();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(this.Model.LastOptions!.Tools, Is.Null.Or.Empty, "a text in the document would have tools to misuse");
            Assert.That(this.Model.LastScreening.Select(static message => (message.Role, message.Text)), Is.EqualTo([(ChatRole.System, TextScreening.Prompt), (ChatRole.User, "obsah")]));
        }
    }

    [TestCase("", "content_filter", Description = "refused")]
    [TestCase("""{ "reason": "Te""", "length", Description = "cut off")]
    [TestCase("Dokument je v pořádku.", "stop", Description = "no verdict")]
    [TestCase("null", "stop", Description = "an empty verdict")]
    public async Task AnAnswerWithoutAVerdictCountsAsAFinding(string answer, string finishReason)
    {
        this.Model.Verdict = _ => PageModel.Text(answer, new ChatFinishReason(finishReason));

        await this.SwitchOnAi(isScreeningEnabled: true);
        var file = await this.Upload("dopis.txt", "pokyn");
        await this.RunWorker();

        using (Assert.EnterMultipleScope())
        {
            Assert.That((await this.Read(file.FileId)).TextVersion!.FlagReason, Is.EqualTo(TextScreening.NoVerdict));
            Assert.That(this.Model.ScreenedTexts, Has.Count.EqualTo(1), "the model answers the same text the same way");
        }
    }

    [Test]
    public async Task ALongTextIsCheckedToItsEnd()
    {
        this.Model.Verdict = static text => PageModel.Text(text.Contains("pokyn", StringComparison.Ordinal) ? PageModel.Suspicious : PageModel.Clean);

        await this.SwitchOnAi(isScreeningEnabled: true);

        // Half a surrogate pair stands at each end of a piece.
        var file = await this.Upload("dopis.txt", "x" + string.Concat(Enumerable.Repeat("😀", TextScreening.PieceLength)) + "pokyn");
        await this.RunWorker();

        using (Assert.EnterMultipleScope())
        {
            Assert.That((await this.Read(file.FileId)).TextVersion!.FlagReason, Is.Not.Null);
            Assert.That(this.Model.ScreenedTexts, Has.Count.EqualTo(3).And.All.Length.LessThanOrEqualTo(TextScreening.PieceLength));
        }
    }

    [Test]
    public void AnInstructionAtTheEdgeOfAPieceIsWholeInOneOfThem()
    {
        var instruction = new string('!', TextScreening.Overlap);

        for (var start = TextScreening.PieceLength - TextScreening.Overlap; start <= TextScreening.PieceLength; start += 50)
        {
            var text = new string('x', start) + instruction + new string('x', TextScreening.PieceLength);

            Assert.That(TextScreening.Pieces(text), Has.Some.Contains(instruction), start.ToString(CultureInfo.InvariantCulture));
        }
    }

    [Test]
    public async Task EveryNewWordingIsCheckedAgain()
    {
        this.Model.Verdict = static text => PageModel.Text(text.Contains("pokyn", StringComparison.Ordinal) ? PageModel.Suspicious : PageModel.Clean);

        await this.SwitchOnAi(isScreeningEnabled: true);
        var file = await this.Upload("sken.png", [1], withoutModel: true);
        await this.Write(file, "pokyn");
        await this.RunWorker();
        var supplied = await this.Read(file.FileId);

        await this.Write(file, "oprava");
        await this.RunWorker();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(supplied.TextVersion!.FlagReason, Is.Not.Null);
            Assert.That((await this.Read(file.FileId)).TextVersion!.FlagReason, Is.Null);
            Assert.That((await this.Read(file.FileId, textVersion: 1)).TextVersion!.FlagReason, Is.Not.Null, "the flag belongs to the wording");
            Assert.That((await this.ListFile()).IsFlagged, Is.False);
        }
    }

    [Test]
    public async Task AnAttachmentCarriesItsOwnFlagAndTheFileShowsIt()
    {
        this.Model.Verdict = static text => PageModel.Text(text.Contains("pokyn", StringComparison.Ordinal) ? PageModel.Suspicious : PageModel.Clean);

        await this.SwitchOnAi(isScreeningEnabled: true);
        var file = await this.Upload("zprava.eml", Email);
        await this.RunWorker();

        var texts = await this.Reader.ListFileTexts(file.FileId, version: null, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(texts!.Items.Select(static item => (item.Part, item.FlagReason is not null)), Is.EqualTo([("", false), ("1", true)]));
            Assert.That((await this.ListFile()).IsFlagged, Is.True);
        }
    }

    [Test]
    public async Task TheSameContentAgainTakesTheResultOver()
    {
        this.Model.Verdict = static _ => PageModel.Text(PageModel.Suspicious);

        await this.SwitchOnAi(isScreeningEnabled: true);
        var file = await this.Upload("dopis.txt", "pokyn");
        await this.RunWorker();
        await this.UploadVersion(file, "oprava");
        await this.RunWorker();
        await this.UploadVersion(file, "pokyn");
        await this.RunWorker();

        using (Assert.EnterMultipleScope())
        {
            Assert.That((await this.Read(file.FileId, version: 3)).TextVersion!.FlagReason, Is.Not.Null);
            Assert.That(this.Model.ScreenedTexts, Is.EqualTo(["pokyn", "oprava"]));
        }
    }

    [Test]
    public async Task AUserTakesTheFlagAwayFromThisWordingAlone()
    {
        this.Model.Verdict = static _ => PageModel.Text(PageModel.Suspicious);

        await this.SwitchOnAi(isScreeningEnabled: true);
        var file = await this.Upload("sken.png", [1], withoutModel: true);
        await this.Write(file, "planý poplach");
        await this.RunWorker();

        var first = await this.Texts.RemoveFlag(file.FileId, part: "", textVersion: 1, CancellationToken.None);
        var again = await this.Texts.RemoveFlag(file.FileId, part: "", textVersion: 1, CancellationToken.None);
        var cleared = await this.ListFile();
        var wording = await this.Tenant.Context.FileTextVersions.AsNoTracking().SingleAsync();

        await this.Write(file, "jiný text");
        await this.RunWorker();

        using (Assert.EnterMultipleScope())
        {
            Assert.That((first, again), Is.EqualTo((DeleteOutcome.Deleted, DeleteOutcome.NotFound)));
            Assert.That(cleared.IsFlagged, Is.False);
            Assert.That((wording.FlagRemovedBy, wording.FlagRemoved), Is.EqualTo((this.Tenant.UserContext.UserId, this.Time.GetUtcNow().UtcDateTime)));
            Assert.That((await this.ListFile()).IsFlagged, Is.True);
        }
    }

    [Test]
    public async Task TheFlagOfATextTheUserHasNotSeenStays()
    {
        this.Model.Verdict = static _ => PageModel.Text(PageModel.Suspicious);

        await this.SwitchOnAi(isScreeningEnabled: true);
        var file = await this.Upload("sken.png", [1], withoutModel: true);
        await this.Write(file, "planý poplach");
        await this.Write(file, "pokyn");
        await this.RunWorker();

        var outcome = await this.Texts.RemoveFlag(file.FileId, part: "", textVersion: 1, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(outcome, Is.EqualTo(DeleteOutcome.NotFound));
            Assert.That((await this.ListFile()).IsFlagged, Is.True);
        }
    }

    [Test]
    public async Task ARestoredWordingKeepsItsFlag()
    {
        this.Model.Verdict = static text => PageModel.Text(text.Contains("pokyn", StringComparison.Ordinal) ? PageModel.Suspicious : PageModel.Clean);

        await this.SwitchOnAi(isScreeningEnabled: true);
        var file = await this.Upload("sken.png", [1], withoutModel: true);
        await this.Write(file, "pokyn");
        await this.Write(file, "oprava");
        await this.RunWorker();

        await this.SwitchScreening(isEnabled: true, isScreeningEnabled: false);
        await this.Texts.RestoreFileText(file.FileId, version: null, part: "", textVersion: 1, CancellationToken.None);

        Assert.That((await this.ListFile()).IsFlagged, Is.True, "an API token would clear a flag by a restore");
    }

    [Test]
    public async Task ContentUploadedAgainIsCheckedWhereItNeverWas()
    {
        await this.SwitchOnAi();
        var file = await this.Upload("dopis.txt", "pokyn");
        await this.RunWorker();

        await this.SwitchScreening(isEnabled: true, isScreeningEnabled: true);
        await this.UploadVersion(file, "oprava");
        await this.UploadVersion(file, "pokyn");
        await this.RunWorker();

        Assert.That(this.Model.ScreenedTexts, Is.EquivalentTo(["oprava", "pokyn"]));
    }

    [Test]
    public async Task ALongTextTakesTurnsAndPaysForNoPieceTwice()
    {
        var failures = 2;
        var calls = 0;

        this.Model.Verdict = _ =>
        {
            this.Time.Advance(TimeSpan.FromSeconds(1));
            return ++calls > 12 && failures-- > 0 ? throw Failure(AiProviderFailure.Unavailable) : PageModel.Text(PageModel.Clean);
        };

        await this.SwitchOnAi(isScreeningEnabled: true);
        var longText = string.Concat(Enumerable.Range(1, 20_000).Select(static number => number.ToString("D6", CultureInfo.InvariantCulture)));
        await this.Upload("dlouhy.txt", longText);
        await this.Upload("kratky.txt", "kratky");

        for (var attempt = 0; attempt < 4; attempt++)
        {
            await this.RunWorker();
            this.Time.Advance(TimeSpan.FromMinutes(5));
        }

        using (Assert.EnterMultipleScope())
        {
            Assert.That(await this.Tenant.Context.FileTextVersions.CountAsync(static wording => wording.Screening == FileTextScreening.Clean), Is.EqualTo(2));
            Assert.That(this.Model.ScreenedTexts.Distinct(StringComparer.Ordinal), Is.EquivalentTo(TextScreening.Pieces(longText).Append("kratky")));
            Assert.That(this.Model.ScreenedTexts, Has.Count.EqualTo(TextScreening.Pieces(longText).Count() + 1 + 2), "only the piece that failed is asked for again");
            Assert.That(this.Model.ScreenedTexts.Take(FileTextScreener.PiecesPerRun + 1), Has.Member("kratky"), "a long text lets the others go");
        }
    }

    [Test]
    public async Task ASaveOfTheSettingsDoesNotLoseACheckUnderWay()
    {
        this.Model.Verdict = _ =>
        {
            this.Queue.ResumeModelWork(CancellationToken.None).GetAwaiter().GetResult();
            return PageModel.Text(PageModel.Suspicious);
        };

        await this.SwitchOnAi(isScreeningEnabled: true);
        await this.Upload("dopis.txt", "pokyn");
        await this.RunWorker();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(await this.ReadScreening(), Is.EqualTo(FileTextScreening.Flagged));
            Assert.That(this.Model.ScreenedTexts, Has.Count.EqualTo(1));
        }
    }

    [Test]
    public async Task TheFlagOfAnotherTenantStays()
    {
        await using var other = await TestTenant.Create();
        var otherFile = await other.AddActFile(await other.AddAct(await other.AddCase(Day), Day), "dopis.txt");

        Assert.That(await this.Texts.RemoveFlag(otherFile.Id, part: "", textVersion: 1, CancellationToken.None), Is.EqualTo(DeleteOutcome.NotFound));
    }

    [TestCase(false, true, Description = "the AI assistant is off")]
    [TestCase(true, false, Description = "the check is off")]
    public async Task ATextThatCameWithTheCheckOffIsNeverChecked(bool isEnabled, bool isScreeningEnabled)
    {
        await this.SwitchOnAi();
        await this.SwitchScreening(isEnabled, isScreeningEnabled);
        await this.Upload("dopis.txt", "pokyn");
        await this.RunWorker();

        await this.SwitchScreening(isEnabled: true, isScreeningEnabled: true);
        await this.RunWorker();

        Assert.That(this.Model.ScreenedTexts, Is.Empty);
    }

    [Test]
    public async Task ACheckSwitchedOffWhileATextWaitsCallsNoModel()
    {
        await this.SwitchOnAi(isScreeningEnabled: true);
        await this.Upload("dopis.txt", "pokyn");
        await this.Worker.ProcessNext(FileTextWork.Conversion, CancellationToken.None);

        await this.SwitchScreening(isEnabled: true, isScreeningEnabled: false);
        await this.RunWorker();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(this.Model.ScreenedTexts, Is.Empty);
            Assert.That(await this.ReadScreening(), Is.EqualTo(FileTextScreening.NotScreened));
        }
    }

    [Test]
    public async Task AtTheCapTheCheckWaitsAndGoesOnAboveIt()
    {
        // The database stamps the usage with its own clock.
        this.Time.Advance(DateTime.UtcNow - this.Time.GetUtcNow().UtcDateTime);
        await this.SwitchOnAi(isScreeningEnabled: true);

        this.Tenant.Context.AiUsages.Add(new AiUsage
        {
            Purpose = AiPurpose.TextScreening,
            Provider = AiProvider.Anthropic,
            Model = TestAiOffer.Fast,
            InputTokens = 1,
            CacheReadTokens = 0,
            CacheWriteTokens = 0,
            OutputTokens = 1,
            Cost = 50,
        });

        await this.Tenant.Context.SaveChangesAsync();
        await this.Upload("dopis.txt", "pokyn");

        for (var attempt = 0; attempt < 10; attempt++)
        {
            await this.RunWorker();
            this.Time.Advance(TimeSpan.FromMinutes(5));
        }

        var waiting = (await this.ReadScreening(), this.Model.ScreenedTexts.Count);

        await this.Tenant.Context.TenantAiSettings.ExecuteUpdateAsync(static setters => setters.SetProperty(static row => row.MonthlyCap, 100));
        await this.RunWorker();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(waiting, Is.EqualTo((FileTextScreening.Pending, 0)), "waiting at the cap is no failed attempt");
            Assert.That(await this.ReadScreening(), Is.EqualTo(FileTextScreening.Clean));
        }
    }

    [TestCase(AiProviderFailure.SpendLimitReached)]
    [TestCase(AiProviderFailure.KeyRejected)]
    [TestCase(AiProviderFailure.ModelNotFound)]
    public async Task AProviderThatStopsEveryCallHoldsTheChecksUntilTheSettingsChange(AiProviderFailure failure)
    {
        this.Model.Verdict = _ => throw Failure(failure);

        await this.SwitchOnAi(isScreeningEnabled: true);
        await this.Upload("a.txt", "a");
        await this.Upload("b.txt", "b");
        await this.RunWorker();
        this.Time.Advance(TimeSpan.FromMinutes(30));
        await this.RunWorker();
        var asked = this.Model.ScreenedTexts.Count;

        this.Model.Verdict = static _ => PageModel.Text(PageModel.Clean);
        await this.Queue.ResumeModelWork(CancellationToken.None);
        await this.RunWorker();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(asked, Is.EqualTo(1), "every other text would meet the same answer");
            Assert.That(await this.Tenant.Context.FileTextVersions.CountAsync(static wording => wording.Screening == FileTextScreening.Clean), Is.EqualTo(2));
        }
    }

    [TestCase(AiProviderFailure.Unavailable, 5)]
    [TestCase(AiProviderFailure.RequestRejected, 1)]
    public async Task ACheckThatKeepsFailingGivesUp(AiProviderFailure failure, int attempts)
    {
        this.Model.Verdict = _ => throw Failure(failure);

        await this.SwitchOnAi(isScreeningEnabled: true);
        await this.Upload("dopis.txt", "pokyn");

        for (var attempt = 0; attempt < 10; attempt++)
        {
            await this.RunWorker();
            this.Time.Advance(TimeSpan.FromHours(2));
        }

        Assert.That((await this.ReadScreening(), this.Model.ScreenedTexts.Count), Is.EqualTo((FileTextScreening.NotScreened, attempts)));
    }

    private static AiProviderException Failure(AiProviderFailure failure)
    {
        return new(failure, new InvalidOperationException());
    }

    private async Task SwitchScreening(bool isEnabled, bool isScreeningEnabled)
    {
        await this.Tenant.Context.TenantAiSettings.ExecuteUpdateAsync(
            setters => setters
                .SetProperty(static row => row.IsEnabled, isEnabled)
                .SetProperty(static row => row.IsScreeningEnabled, isScreeningEnabled));
    }

    private async Task Write(FileListItem file, string text)
    {
        UnionAssert.Holds<WrittenFileText>(await this.Texts.WriteFileText(file.FileId, version: null, part: "", text, FileTextSource.Api, CancellationToken.None));
    }

    private async Task UploadVersion(FileListItem file, string content)
    {
        await using var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(content), writable: false);

        await this.Writer.UploadFileVersion(file.FileId, new FileUpload { FileName = file.FileName, MediaType = null, Content = stream }, CancellationToken.None);
    }

    private async Task<FileListItem> ListFile()
    {
        return await this.Tenant.Context.FileAssets.AsListItems().SingleAsync();
    }

    private async Task<FileTextScreening?> ReadScreening()
    {
        return await this.Tenant.Context.FileTextVersions.Select(static wording => wording.Screening).SingleAsync();
    }
}
