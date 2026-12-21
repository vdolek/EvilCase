using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.Business.Files.Signatures;
using EvilBrains.EvilCase.Data.Entities;
using EvilBrains.EvilCase.Files;
using EvilBrains.EvilCase.Tests.Auth;
using EvilBrains.EvilCase.Tests.Data;
using EvilBrains.EvilCase.Tests.Frontend;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;

namespace EvilBrains.EvilCase.Tests.Files.Signatures;

public class FileSignatureReaderTests : TenantFixture
{
    private static readonly DateOnly Day = new(2026, 8, 21);

    private static readonly DateTimeOffset Timestamped = new(2025, 6, 1, 12, 0, 0, TimeSpan.Zero);

    private static readonly DateTime Now = new(2026, 10, 27, 9, 0, 0, DateTimeKind.Utc);

    private TestPki pki = null!;

    private IFileBlobStore blobs = null!;

    private MemoryCache cache = null!;

    [SetUp]
    public void SetUpReader()
    {
        this.pki = TestPki.Create();
        this.blobs = Substitute.For<IFileBlobStore>();
        this.cache = new MemoryCache(new MemoryCacheOptions());
    }

    [TearDown]
    public void TearDownReader()
    {
        this.cache.Dispose();
        this.pki.Dispose();
    }

    [Test]
    public async Task AStoredDataMessageReadsItsVerdict()
    {
        var file = await this.AddSealedFile();

        var signature = await this.Reader(new StubSignatureRevocation(SignatureRevocationStatus.NotRevoked)).ReadFileSignature(file.Id, version: null, CancellationToken.None);

        Assert.That(signature?.State, Is.EqualTo(FileSignatureState.Valid));
    }

    [Test]
    public async Task AnOlderVersionIsReadWhenTheRequestNamesIt()
    {
        var file = await this.AddSealedFile();
        var firstVersion = file.Versions.Single();
        var secondVersion = await this.Tenant.AddFileVersion(file);
        this.ServeSealedMessage(secondVersion.StoragePath);

        var signature = await this.Reader(new StubSignatureRevocation(SignatureRevocationStatus.NotRevoked)).ReadFileSignature(file.Id, version: 1, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(signature?.State, Is.EqualTo(FileSignatureState.Valid));
            this.blobs.Received(1).ReadFileBlob(firstVersion.StoragePath);
            this.blobs.DidNotReceive().ReadFileBlob(secondVersion.StoragePath);
        }
    }

    [Test]
    public async Task AMissingVersionIsNotFound()
    {
        var file = await this.AddSealedFile();

        var signature = await this.Reader(new StubSignatureRevocation(SignatureRevocationStatus.NotRevoked)).ReadFileSignature(file.Id, version: 2, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(signature, Is.Null);
            this.blobs.DidNotReceiveWithAnyArgs().ReadFileBlob(default!);
        }
    }

    [Test]
    public async Task ANewVersionIsNeverAnsweredFromTheVerdictBeforeIt()
    {
        var file = await this.AddSealedFile();
        var reader = this.Reader(new StubSignatureRevocation(SignatureRevocationStatus.NotRevoked));

        await reader.ReadFileSignature(file.Id, version: null, CancellationToken.None);

        var secondVersion = await this.Tenant.AddFileVersion(file);
        this.ServeSealedMessage(secondVersion.StoragePath);

        await reader.ReadFileSignature(file.Id, version: null, CancellationToken.None);

        this.blobs.Received(1).ReadFileBlob(secondVersion.StoragePath);
    }

    [Test]
    public async Task AFileOfAnotherTenantIsNotFound()
    {
        await using var other = await TestTenant.Create();
        var otherFile = await other.AddActFile(await other.AddAct(await other.AddCase(Day), Day), "cizi.zfo");
        this.ServeSealedMessage(otherFile.Versions.Single().StoragePath);

        var signature = await this.Reader(new StubSignatureRevocation(SignatureRevocationStatus.NotRevoked)).ReadFileSignature(otherFile.Id, version: null, CancellationToken.None);

        Assert.That(signature, Is.Null, "the file id alone never reaches another tenant's file");
    }

    [Test]
    public async Task AnUnknownFileIsNotFound()
    {
        var signature = await this.Reader(new StubSignatureRevocation(SignatureRevocationStatus.NotRevoked)).ReadFileSignature(Guid.CreateVersion7(), version: null, CancellationToken.None);

        Assert.That(signature, Is.Null);
    }

    [Test]
    public async Task AFileWhoseBlobIsGoneIsNotFound()
    {
        var act = await this.Tenant.AddAct(await this.Tenant.AddCase(Day), Day);
        var file = await this.Tenant.AddActFile(act, "zprava.zfo");

        var signature = await this.Reader(new StubSignatureRevocation(SignatureRevocationStatus.NotRevoked)).ReadFileSignature(file.Id, version: null, CancellationToken.None);

        Assert.That(signature, Is.Null);
    }

    [Test]
    public async Task AFileOverTheLimitIsUnverifiableWithoutReadingItsBlob()
    {
        var act = await this.Tenant.AddAct(await this.Tenant.AddCase(Day), Day);
        var file = await this.Tenant.AddActFile(act, "zprava.zfo", sizeBytes: FileLimits.MaxDataMessageBytes + 1);

        var signature = await this.Reader(new StubSignatureRevocation(SignatureRevocationStatus.NotRevoked)).ReadFileSignature(file.Id, version: null, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(signature?.State, Is.EqualTo(FileSignatureState.Unverifiable), "a message that was never read is not invalid");
            Assert.That(signature?.Problem, Is.EqualTo(FileSignatureProblem.TooLarge));
            this.blobs.DidNotReceiveWithAnyArgs().ReadFileBlob(default!);
        }
    }

    [Test]
    public async Task ASecondReadReusesTheVerdict()
    {
        var file = await this.AddSealedFile();
        var revocation = new StubSignatureRevocation(SignatureRevocationStatus.NotRevoked);
        var reader = this.Reader(revocation);

        await reader.ReadFileSignature(file.Id, version: null, CancellationToken.None);
        var second = await reader.ReadFileSignature(file.Id, version: null, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(second?.State, Is.EqualTo(FileSignatureState.Valid));
            Assert.That(revocation.Checks, Is.EqualTo(1), "a verified signature is not verified again while cached");
            this.blobs.Received(1).ReadFileBlob(file.Versions.Single().StoragePath);
        }
    }

    [Test]
    public async Task AnUnverifiableVerdictIsAskedForAgain()
    {
        var file = await this.AddSealedFile();
        var revocation = new StubSignatureRevocation(SignatureRevocationStatus.Unknown);
        var reader = this.Reader(revocation);

        await reader.ReadFileSignature(file.Id, version: null, CancellationToken.None);
        var second = await reader.ReadFileSignature(file.Id, version: null, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(second?.State, Is.EqualTo(FileSignatureState.Unverifiable));
            Assert.That(revocation.Checks, Is.EqualTo(2), "an unverifiable verdict is never cached, so the next read asks PostSignum again");
        }
    }

    [Test]
    public async Task TheFirstConclusiveVerdictIsStoredOnceAndNeverOverwritten()
    {
        var file = await this.AddSealedFile();
        var versionId = file.Versions.Single().Id;
        var time = new TestTimeProvider(Now);

        var unverifiable = await this.Reader(new StubSignatureRevocation(SignatureRevocationStatus.Unknown), time).ReadFileSignature(file.Id, version: null, CancellationToken.None);
        var unverifiableRow = await this.StoredVerification(versionId);

        time.Advance(TimeSpan.FromDays(1));
        var valid = await this.Reader(new StubSignatureRevocation(SignatureRevocationStatus.NotRevoked), time).ReadFileSignature(file.Id, version: null, CancellationToken.None);

        time.Advance(TimeSpan.FromDays(1));
        this.cache.Clear();
        var revoked = await this.Reader(new StubSignatureRevocation(SignatureRevocationStatus.Revoked), time).ReadFileSignature(file.Id, version: null, CancellationToken.None);

        var first = new FirstSignatureVerification { Verified = Now.AddDays(1), Valid = true };

        using (Assert.EnterMultipleScope())
        {
            Assert.That(unverifiable?.FirstVerification, Is.Null);
            Assert.That(unverifiableRow, Is.EqualTo((default(DateTime?), default(bool?))), "an unverifiable verdict is not stored");
            Assert.That(valid?.FirstVerification, Is.EqualTo(first));
            Assert.That(revoked?.State, Is.EqualTo(FileSignatureState.Invalid));
            Assert.That(revoked?.FirstVerification, Is.EqualTo(first), "a later verdict never overwrites the first one");
            Assert.That(await this.StoredVerification(versionId), Is.EqualTo((first.Verified, (bool?)true)));
        }
    }

    [Test]
    public async Task AFileThatIsNoDataMessageStoresNoVerdict()
    {
        var act = await this.Tenant.AddAct(await this.Tenant.AddCase(Day), Day);
        var file = await this.Tenant.AddActFile(act, "Smlouva.pdf.p7m");
        var signed = SignedFile.Sign("%PDF"u8.ToArray(), detached: false);
        this.blobs.ReadFileBlob(file.Versions.Single().StoragePath).Returns(_ => new MemoryStream(signed, writable: false));

        var signature = await this.Reader(new StubSignatureRevocation(SignatureRevocationStatus.NotRevoked)).ReadFileSignature(file.Id, version: null, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(signature?.Problem, Is.EqualTo(FileSignatureProblem.NotDataMessage));
            Assert.That(await this.StoredVerification(file.Versions.Single().Id), Is.EqualTo((default(DateTime?), default(bool?))), "a signed file's first verdict belongs to its signers");
        }
    }

    private FileSignatureReader Reader(StubSignatureRevocation revocation, TimeProvider? time = null)
    {
        return new FileSignatureReader(this.Tenant.Session, this.blobs, this.pki.Trust, revocation, time ?? new TestTimeProvider(Now), this.cache, NullLogger<FileSignatureReader>.Instance);
    }

    private async Task<(DateTime?, bool?)> StoredVerification(Guid versionId)
    {
        var row = await this.Tenant.Context.FileVersions.AsNoTracking().SingleAsync(version => version.Id == versionId);

        return (row.SignatureVerified, row.SignatureValid);
    }

    private async Task<FileAsset> AddSealedFile()
    {
        var act = await this.Tenant.AddAct(await this.Tenant.AddCase(Day), Day);
        var file = await this.Tenant.AddActFile(act, "zprava.zfo");
        this.ServeSealedMessage(file.Versions.Single().StoragePath);

        return file;
    }

    private void ServeSealedMessage(string storagePath)
    {
        var seal = this.pki.IssueSeal(new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero), new DateTimeOffset(2030, 1, 1, 0, 0, 0, TimeSpan.Zero));
        var zfo = SealedZfo.Seal(SyntheticZfo.MessageXml(SyntheticZfo.Namespace, []), seal, this.pki.IssueTsa(), Timestamped);

        this.blobs.ReadFileBlob(storagePath).Returns(_ => new MemoryStream(zfo, writable: false));
    }
}
