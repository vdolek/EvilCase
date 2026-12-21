using EvilBrains.EvilCase.Business.Files;
using EvilBrains.EvilCase.Business.Files.Signatures;
using EvilBrains.EvilCase.Files;
using EvilBrains.EvilCase.Tests.Data;
using EvilBrains.EvilCase.Tests.Files.Signatures;

namespace EvilBrains.EvilCase.Tests.Files;

public class FileSignedRevisionReaderTests : TenantFixture
{
    private static readonly DateOnly Day = new(2026, 8, 21);

    private static readonly byte[] Pdf = SignedPdf.Build(static _ => [0x30], static _ => [0x30]);

    private IFileBlobStore blobs = null!;

    private FileReader reader = null!;

    [SetUp]
    public void SetUpReader()
    {
        this.blobs = Substitute.For<IFileBlobStore>();
        this.reader = new FileReader(this.Tenant.Session, this.blobs);
    }

    [Test]
    public async Task TheSignedRevisionIsReadFromTheVersionTheRequestNames()
    {
        var act = await this.Tenant.AddAct(await this.Tenant.AddCase(Day), Day);
        var file = await this.Tenant.AddActFile(act, "Smlouva.pdf", sizeBytes: Pdf.Length);
        this.Serve(file.Versions.Single().StoragePath);
        await this.Tenant.AddFileVersion(file);

        var download = await this.reader.OpenFileSignedRevision(file.Id, version: 1, number: 1, CancellationToken.None);

        var length = PdfSignatures.SignedRevisionLength(Pdf, 1)!.Value;
        Assert.That(await ReadBytes(download), Is.EqualTo(Pdf[..(int)length]), "an older version named by the request serves its own signed revision");
    }

    [Test]
    public async Task ASignedRevisionOfAnotherTenantsFileIsNotFound()
    {
        await using var other = await TestTenant.Create();
        var otherFile = await other.AddActFile(await other.AddAct(await other.AddCase(Day), Day), "cizi.pdf", sizeBytes: Pdf.Length);
        this.Serve(otherFile.Versions.Single().StoragePath);

        var download = await this.reader.OpenFileSignedRevision(otherFile.Id, version: null, number: 1, CancellationToken.None);

        Assert.That(download, Is.Null, "the file id alone never reaches another tenant's file");
    }

    private static async Task<byte[]?> ReadBytes(FileDownload? download)
    {
        if (download is null)
            return null;

        await using var content = download.Content;
        await using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer);

        return buffer.ToArray();
    }

    private void Serve(string storagePath)
    {
        this.blobs.ReadFileBlob(storagePath).Returns(static _ => new MemoryStream(Pdf, writable: false));
    }
}
