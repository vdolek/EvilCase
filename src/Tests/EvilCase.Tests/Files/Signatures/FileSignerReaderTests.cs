using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.Business.Files.Signatures;
using EvilBrains.EvilCase.Data.Entities;
using EvilBrains.EvilCase.Files;
using EvilBrains.EvilCase.Tests.Auth;
using EvilBrains.EvilCase.Tests.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;

namespace EvilBrains.EvilCase.Tests.Files.Signatures;

public class FileSignerReaderTests : TenantFixture
{
    private static readonly DateOnly Day = new(2026, 8, 21);

    private static readonly DateTime Now = new(2026, 10, 27, 9, 0, 0, DateTimeKind.Utc);

    private static readonly byte[] Pdf = "%PDF-1.4"u8.ToArray();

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
    public async Task AStoredSignedFileListsItsSigners()
    {
        var act = await this.Tenant.AddAct(await this.Tenant.AddCase(Day), Day);
        var file = await this.Tenant.AddActFile(act, "Smlouva.pdf.p7m");
        this.ServeSignedFile(file.Versions.Single().StoragePath);

        var response = await this.Reader().ListFileSigners(file.Id, version: null, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response?.Problem, Is.Null);
            Assert.That(response?.Signers.Select(static signer => signer.Name), Is.EqualTo(["Testovací podepisující"]));
        }
    }

    [Test]
    public async Task AListedFileOfAnotherTenantIsNotFound()
    {
        await using var other = await TestTenant.Create();
        var otherFile = await other.AddActFile(await other.AddAct(await other.AddCase(Day), Day), "cizi.pdf.p7m");
        this.ServeSignedFile(otherFile.Versions.Single().StoragePath);

        var response = await this.Reader().ListFileSigners(otherFile.Id, version: null, CancellationToken.None);

        Assert.That(response, Is.Null, "the file id alone never reaches another tenant's file");
    }

    [Test]
    public async Task AListedFileWhoseBlobIsGoneIsNotFound()
    {
        var act = await this.Tenant.AddAct(await this.Tenant.AddCase(Day), Day);
        var file = await this.Tenant.AddActFile(act, "Smlouva.pdf.p7m");

        var response = await this.Reader().ListFileSigners(file.Id, version: null, CancellationToken.None);

        Assert.That(response, Is.Null);
    }

    [Test]
    public async Task ADetachedSignatureNamesItsSignedFile()
    {
        var act = await this.Tenant.AddAct(await this.Tenant.AddCase(Day), Day);
        var pdf = await this.Tenant.AddActFile(act, "Smlouva.pdf");
        var signature = await this.Tenant.AddActFile(act, "Smlouva.pdf.p7s");
        this.ServeSignedFile(signature.Versions.Single().StoragePath, detached: true);

        var response = await this.Reader().ListFileSigners(signature.Id, version: null, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response?.SignedFile?.FileId, Is.EqualTo(pdf.Id));
            Assert.That(response?.SignedFileProblem, Is.Null);
        }
    }

    [Test]
    public async Task ADetachedSignatureWithoutItsFileSaysSo()
    {
        var act = await this.Tenant.AddAct(await this.Tenant.AddCase(Day), Day);
        var signature = await this.Tenant.AddActFile(act, "Smlouva.pdf.p7s");
        this.ServeSignedFile(signature.Versions.Single().StoragePath, detached: true);

        var response = await this.Reader().ListFileSigners(signature.Id, version: null, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response?.SignedFile, Is.Null);
            Assert.That(response?.SignedFileProblem, Is.EqualTo(DetachedSignatureProblem.Missing));
        }
    }

    [Test]
    public async Task AnAttachedSignatureHasNoSignedFile()
    {
        var act = await this.Tenant.AddAct(await this.Tenant.AddCase(Day), Day);
        await this.Tenant.AddActFile(act, "Smlouva.pdf");
        var signature = await this.Tenant.AddActFile(act, "Smlouva.pdf.p7m");
        this.ServeSignedFile(signature.Versions.Single().StoragePath);

        var response = await this.Reader().ListFileSigners(signature.Id, version: null, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response?.SignedFile, Is.Null, "a signature with its document inside signs no other file");
            Assert.That(response?.SignedFileProblem, Is.Null);
        }
    }

    [Test]
    public async Task TheSignersOfTheVersionTheRequestNamesAreRead()
    {
        var act = await this.Tenant.AddAct(await this.Tenant.AddCase(Day), Day);
        var file = await this.Tenant.AddActFile(act, "Smlouva.pdf.p7m");
        this.ServeSignedFile(file.Versions.Single().StoragePath);
        await this.Tenant.AddFileVersion(file);

        var named = await this.Reader().ListFileSigners(file.Id, version: 1, CancellationToken.None);
        var current = await this.Reader().ListFileSigners(file.Id, version: null, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(named?.Signers.Select(static signer => signer.Name), Is.EqualTo(["Testovací podepisující"]));
            Assert.That(current, Is.Null, "the current version is the second one, whose blob is gone");
        }
    }

    [Test]
    public async Task AnAttachedSignatureReadsItsVerdict()
    {
        var act = await this.Tenant.AddAct(await this.Tenant.AddCase(Day), Day);
        var signature = await this.Tenant.AddActFile(act, "Smlouva.pdf.p7m");
        this.Serve(signature, this.Sign(Pdf, detached: false));

        var response = await this.Reader().VerifyFileSigners(signature.Id, version: null, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response?.Signers.Single().State, Is.EqualTo(FileSignatureState.Valid));
            Assert.That(response?.SignedFile, Is.Null);
        }
    }

    [Test]
    public async Task APdfIsVerifiedByTheSignaturesItCarries()
    {
        var act = await this.Tenant.AddAct(await this.Tenant.AddCase(Day), Day);
        var file = await this.Tenant.AddActFile(act, "Smlouva.pdf");
        this.Serve(file, SignedPdf.Build(covered => this.Sign(covered, detached: true)));

        var response = await this.Reader().VerifyFileSigners(file.Id, version: null, CancellationToken.None);

        Assert.That(response?.Signers.Single().State, Is.EqualTo(FileSignatureState.Valid));
    }

    [Test]
    public async Task ADetachedSignatureIsVerifiedAgainstTheFileOfItsName()
    {
        var (pdf, signature) = await this.AddDetachedPair();

        var response = await this.Reader().VerifyFileSigners(signature.Id, version: null, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response?.Signers.Single().State, Is.EqualTo(FileSignatureState.Valid));
            Assert.That(response?.SignedFile?.FileId, Is.EqualTo(pdf.Id));
        }
    }

    [Test]
    public async Task ADetachedSignatureOverOtherContentIsInvalid()
    {
        var (pdf, signature) = await this.AddDetachedPair();
        this.Serve(pdf, "%PDF-1.5"u8.ToArray());

        var response = await this.Reader().VerifyFileSigners(signature.Id, version: null, CancellationToken.None);

        Assert.That(response?.Signers.Single().Problem, Is.EqualTo(FileSignerProblem.ContentMismatch));
    }

    [Test]
    public async Task ADetachedSignatureWithoutItsFileIsUnverifiable()
    {
        var act = await this.Tenant.AddAct(await this.Tenant.AddCase(Day), Day);
        var signature = await this.Tenant.AddActFile(act, "Smlouva.pdf.p7s");
        this.Serve(signature, this.Sign(Pdf, detached: true));

        var response = await this.Reader().VerifyFileSigners(signature.Id, version: null, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response?.Signers.Select(static signer => signer.Problem), Is.All.EqualTo(FileSignerProblem.SignedFileMissing));
            Assert.That(response?.SignedFileProblem, Is.EqualTo(DetachedSignatureProblem.Missing));
            this.blobs.Received(1).ReadFileBlob(Arg.Any<string>());
        }
    }

    [Test]
    public async Task AFileOfTheSignedNameOnAnotherActIsNotPaired()
    {
        var @case = await this.Tenant.AddCase(Day);
        var pdf = await this.Tenant.AddActFile(await this.Tenant.AddAct(@case, Day), "Smlouva.pdf");
        var signature = await this.Tenant.AddActFile(await this.Tenant.AddAct(@case, Day), "Smlouva.pdf.p7s");
        this.Serve(pdf, Pdf);
        this.Serve(signature, this.Sign(Pdf, detached: true));

        var response = await this.Reader().VerifyFileSigners(signature.Id, version: null, CancellationToken.None);

        Assert.That(response?.Signers.Single().Problem, Is.EqualTo(FileSignerProblem.SignedFileMissing), "a signature pairs only within its own act");
    }

    [Test]
    public async Task ASignedFileOverTheLimitIsNotRead()
    {
        var act = await this.Tenant.AddAct(await this.Tenant.AddCase(Day), Day);
        var pdf = await this.Tenant.AddActFile(act, "Smlouva.pdf", sizeBytes: FileLimits.MaxReadBytes + 1);
        var signature = await this.Tenant.AddActFile(act, "Smlouva.pdf.p7s");
        this.Serve(pdf, Pdf);
        this.Serve(signature, this.Sign(Pdf, detached: true));

        var response = await this.Reader().VerifyFileSigners(signature.Id, version: null, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response?.Signers.Single().Problem, Is.EqualTo(FileSignerProblem.SignedFileTooLarge));
            Assert.That(response?.SignedFile?.FileId, Is.EqualTo(pdf.Id));
            this.blobs.DidNotReceive().ReadFileBlob(pdf.Versions.Single().StoragePath);
        }
    }

    [Test]
    public async Task ASecondReadReusesTheVerdict()
    {
        var (_, signature) = await this.AddDetachedPair();
        var revocation = new StubSignatureRevocation(SignatureRevocationStatus.NotRevoked);
        var reader = this.Reader(revocation);

        await reader.VerifyFileSigners(signature.Id, version: null, CancellationToken.None);
        var second = await reader.VerifyFileSigners(signature.Id, version: null, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(second?.Signers.Single().State, Is.EqualTo(FileSignatureState.Valid));
            Assert.That(revocation.Checks, Is.EqualTo(1), "a verified signature is not verified again while cached");
            this.blobs.Received(1).ReadFileBlob(signature.Versions.Single().StoragePath);
        }
    }

    [Test]
    public async Task AnotherSignedFileUnderTheNameIsVerifiedAgain()
    {
        var (pdf, signature) = await this.AddDetachedPair();
        var reader = this.Reader();

        var first = await reader.VerifyFileSigners(signature.Id, version: null, CancellationToken.None);

        await this.Tenant.Context.FileAssets
            .Where(file => file.Id == pdf.Id)
            .ExecuteDeleteAsync();

        var replacement = await this.Tenant.AddActFile(await this.Tenant.Context.Acts.SingleAsync(), "Smlouva.pdf");
        this.Serve(replacement, "%PDF-1.5"u8.ToArray());

        var second = await reader.VerifyFileSigners(signature.Id, version: null, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(first?.Signers.Single().State, Is.EqualTo(FileSignatureState.Valid));
            Assert.That(second?.Signers.Single().Problem, Is.EqualTo(FileSignerProblem.ContentMismatch), "the cached verdict belongs to the pair, not the signature alone");
        }
    }

    [Test]
    public async Task ANewVersionOfTheSignedFileIsVerifiedAgain()
    {
        var (pdf, signature) = await this.AddDetachedPair();
        var reader = this.Reader();

        var first = await reader.VerifyFileSigners(signature.Id, version: null, CancellationToken.None);

        var newVersion = await this.Tenant.AddFileVersion(pdf);
        this.blobs.ReadFileBlob(newVersion.StoragePath).Returns(static _ => new MemoryStream("%PDF-1.5"u8.ToArray(), writable: false));

        var second = await reader.VerifyFileSigners(signature.Id, version: null, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(first?.Signers.Single().State, Is.EqualTo(FileSignatureState.Valid));
            Assert.That(second?.Signers.Single().Problem, Is.EqualTo(FileSignerProblem.ContentMismatch), "the verdict belongs to the signed file's current version");
        }
    }

    [Test]
    public async Task AnUnverifiableVerdictIsAskedForAgain()
    {
        var (_, signature) = await this.AddDetachedPair();
        var revocation = new StubSignatureRevocation(SignatureRevocationStatus.Unknown);
        var reader = this.Reader(revocation);

        await reader.VerifyFileSigners(signature.Id, version: null, CancellationToken.None);
        var second = await reader.VerifyFileSigners(signature.Id, version: null, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(second?.Signers.Single().Problem, Is.EqualTo(FileSignerProblem.RevocationUnknown));
            Assert.That(revocation.Checks, Is.EqualTo(2), "an unverifiable verdict is never cached, so the next read asks the authority again");
        }
    }

    [Test]
    public async Task AFileOfAnotherTenantIsNotFound()
    {
        await using var other = await TestTenant.Create();
        var otherFile = await other.AddActFile(await other.AddAct(await other.AddCase(Day), Day), "cizi.pdf.p7m");
        this.Serve(otherFile, this.Sign(Pdf, detached: false));

        var response = await this.Reader().VerifyFileSigners(otherFile.Id, version: null, CancellationToken.None);

        Assert.That(response, Is.Null, "the file id alone never reaches another tenant's file");
    }

    [Test]
    public async Task AnUnknownFileIsNotFound()
    {
        var response = await this.Reader().VerifyFileSigners(Guid.CreateVersion7(), version: null, CancellationToken.None);

        Assert.That(response, Is.Null);
    }

    [Test]
    public async Task AVerifiedFileWhoseBlobIsGoneIsNotFound()
    {
        var act = await this.Tenant.AddAct(await this.Tenant.AddCase(Day), Day);
        var signature = await this.Tenant.AddActFile(act, "Smlouva.pdf.p7m");

        var response = await this.Reader().VerifyFileSigners(signature.Id, version: null, CancellationToken.None);

        Assert.That(response, Is.Null);
    }

    [Test]
    public async Task ASignatureOverTheLimitIsTooLargeWithoutReadingItsBlob()
    {
        var act = await this.Tenant.AddAct(await this.Tenant.AddCase(Day), Day);
        var signature = await this.Tenant.AddActFile(act, "Smlouva.pdf.p7m", sizeBytes: FileLimits.MaxReadBytes + 1);

        var response = await this.Reader().VerifyFileSigners(signature.Id, version: null, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response?.Problem, Is.EqualTo(FileSignersProblem.TooLarge));
            this.blobs.DidNotReceiveWithAnyArgs().ReadFileBlob(default!);
        }
    }

    [Test]
    public async Task TheFirstVerdictWithoutAnUnverifiableSignerIsStoredOnceAndNeverOverwritten()
    {
        var (pdf, signature) = await this.AddDetachedPair();
        var versionId = signature.Versions.Single().Id;
        var time = new TestTimeProvider(Now);

        var unverifiable = await this.Reader(new StubSignatureRevocation(SignatureRevocationStatus.Unknown), time).VerifyFileSigners(signature.Id, version: null, CancellationToken.None);
        var unverifiableRow = await this.StoredVerification(versionId);

        time.Advance(TimeSpan.FromDays(1));
        var valid = await this.Reader(time: time).VerifyFileSigners(signature.Id, version: null, CancellationToken.None);

        time.Advance(TimeSpan.FromDays(1));
        this.cache.Clear();
        this.Serve(pdf, "%PDF-1.5"u8.ToArray());
        var mismatch = await this.Reader(time: time).VerifyFileSigners(signature.Id, version: null, CancellationToken.None);

        var first = new FirstSignatureVerification { Verified = Now.AddDays(1), Valid = true };

        using (Assert.EnterMultipleScope())
        {
            Assert.That(unverifiable?.FirstVerification, Is.Null);
            Assert.That(unverifiableRow, Is.EqualTo((default(DateTime?), default(bool?))), "a verdict with an unverifiable signer is not stored");
            Assert.That(valid?.FirstVerification, Is.EqualTo(first));
            Assert.That(mismatch?.Signers.Single().State, Is.EqualTo(FileSignatureState.Invalid));
            Assert.That(mismatch?.FirstVerification, Is.EqualTo(first), "a later verdict never overwrites the first one");
            Assert.That(await this.StoredVerification(versionId), Is.EqualTo((first.Verified, (bool?)true)));
        }
    }

    private async Task<(DateTime?, bool?)> StoredVerification(Guid versionId)
    {
        var row = await this.Tenant.Context.FileVersions.AsNoTracking().SingleAsync(version => version.Id == versionId);

        return (row.SignatureVerified, row.SignatureValid);
    }

    private FileSignerReader Reader(StubSignatureRevocation? revocation = null, TimeProvider? time = null)
    {
        return new FileSignerReader(
            this.Tenant.Session,
            this.blobs,
            this.pki.Trust,
            revocation ?? new StubSignatureRevocation(SignatureRevocationStatus.NotRevoked),
            time ?? new TestTimeProvider(Now),
            this.cache,
            NullLogger<FileSignerReader>.Instance);
    }

    private async Task<(FileAsset Pdf, FileAsset Signature)> AddDetachedPair()
    {
        var act = await this.Tenant.AddAct(await this.Tenant.AddCase(Day), Day);
        var pdf = await this.Tenant.AddActFile(act, "Smlouva.pdf");
        var signature = await this.Tenant.AddActFile(act, "Smlouva.pdf.p7s");
        this.Serve(pdf, Pdf);
        this.Serve(signature, this.Sign(Pdf, detached: true));

        return (pdf, signature);
    }

    private byte[] Sign(byte[] content, bool detached)
    {
        var certificate = this.pki.IssueSeal(
            new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero),
            commonName: "Jan Testovací",
            policy: "0.4.0.194112.1.2");

        return SignedFile.Sign(content, detached, [certificate]);
    }

    private void Serve(FileAsset file, byte[] content)
    {
        this.blobs.ReadFileBlob(file.Versions.Single().StoragePath).Returns(_ => new MemoryStream(content, writable: false));
    }

    private void ServeSignedFile(string storagePath, bool detached = false)
    {
        var signed = SignedFile.Sign("%PDF"u8.ToArray(), detached);

        this.blobs.ReadFileBlob(storagePath).Returns(_ => new MemoryStream(signed, writable: false));
    }
}
