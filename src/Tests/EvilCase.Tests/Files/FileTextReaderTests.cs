using EvilBrains.EvilCase.Business.Files.Text;
using EvilBrains.EvilCase.Tests.Data;
using EvilBrains.EvilCase.Tests.Frontend;
using EvilBrains.EvilCase.Tests.Seeding;

namespace EvilBrains.EvilCase.Tests.Files;

public class FileTextReaderTests : TenantFixture
{
    private static readonly DateOnly Day = new(2026, 8, 21);

    [Test]
    public async Task AnUnreadableFileIsLoggedWithoutTheParsersException()
    {
        var act = await this.Tenant.AddAct(await this.Tenant.AddCase(Day), Day);
        var file = await this.Tenant.AddActFile(act, "Smlouva.pdf");
        var blobs = new FakeFileBlobStore();
        blobs.WrittenByPath[file.Versions.Single().StoragePath] = "not a PDF";
        var logger = new CapturingLogger<FileTextReader>();

        var result = await new FileTextReader(this.Tenant.Session, blobs, logger).ReadFileText(file.Id, version: null, page: 1, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Value, Is.EqualTo(FileTextFailure.Unreadable));
            Assert.That(logger.LoggedWarningOrAbove, Is.True);
            Assert.That(logger.LoggedException, Is.Null, "a parser's message can quote the document, so it never reaches the log");
        }
    }
}
