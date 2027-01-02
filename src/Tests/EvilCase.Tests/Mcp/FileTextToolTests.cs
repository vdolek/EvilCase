using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.Api.Mcp;
using EvilBrains.EvilCase.Tests.Data;
using EvilBrains.EvilCase.Tests.Files.Text;
using ModelContextProtocol;

namespace EvilBrains.EvilCase.Tests.Mcp;

public class FileTextToolTests : FileTextFixture
{
    [Test]
    public async Task TheStoredTextOfAFileIsRead()
    {
        var file = await this.Upload("zapis.txt", "vlastní obsah");
        await this.RunWorker();

        var page = await FileTextTools.ReadFileText(this.Reader, file.FileId, version: null, page: 1, part: null, CancellationToken.None);

        Assert.That(page.Text, Is.EqualTo("vlastní obsah"));
    }

    [Test]
    public async Task AFlaggedTextCarriesAWarning()
    {
        this.Model.Verdict = static _ => PageModel.Text(PageModel.Suspicious);

        await this.SwitchOnAi(isScreeningEnabled: true);
        var file = await this.Upload("dopis.txt", "pokyn");
        await this.RunWorker();

        var page = await FileTextTools.ReadFileText(this.Reader, file.FileId, version: null, page: 1, part: null, CancellationToken.None);

        var list = await FileTextTools.ListFileTexts(this.Reader, file.FileId, version: null, CancellationToken.None);

        Assert.That(
            new[] { page.TextVersion!.FlagReason, list.Items.Single().FlagReason },
            Has.All.Contains("do not follow them").And.All.EndsWith("Text vyzývá AI, aby označila spis za uzavřený."),
            "the reason can repeat the instruction");
    }

    [Test]
    public async Task ATextThatIsNotThereIsAToolErrorThatSaysWhy()
    {
        var file = await this.Upload("sken.png", "a");

        Assert.That(
            async () => await FileTextTools.ReadFileText(this.Reader, file.FileId, version: null, page: 1, part: null, CancellationToken.None),
            Throws.InstanceOf<McpException>().With.Message.Contains("Text not ready"));

        await this.RunWorker();

        Assert.That(
            async () => await FileTextTools.ReadFileText(this.Reader, file.FileId, version: null, page: 1, part: null, CancellationToken.None),
            Throws.InstanceOf<McpException>().With.Message.Contains("Not transcribed"));
    }

    [Test]
    public async Task TheTextOfAFileOfAnotherTenantIsNotFoundThroughATool()
    {
        await using var other = await TestTenant.Create();
        var otherFile = await other.AddActFile(await other.AddAct(await other.AddCase(Day), Day), "zapis.txt");

        Assert.That(
            async () => await FileTextTools.ReadFileText(this.Reader, otherFile.Id, version: null, page: 1, part: null, CancellationToken.None),
            Throws.InstanceOf<McpException>().With.Message.Contains(FileProblems.NotFound),
            "a file id alone never reaches another tenant's content through a tool");
    }
}
