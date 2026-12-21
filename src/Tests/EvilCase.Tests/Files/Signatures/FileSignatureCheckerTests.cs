using System.Threading.Channels;
using EvilBrains.EvilCase.Business.Files.Signatures;
using EvilBrains.EvilCase.Data.DbContexts;
using EvilBrains.EvilCase.Data.Entities;
using EvilBrains.EvilCase.Domain.Users;
using EvilBrains.EvilCase.Files;
using EvilBrains.EvilCase.Tests.Auth;
using EvilBrains.EvilCase.Tests.Data;
using EvilBrains.EvilCase.Tests.Frontend;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace EvilBrains.EvilCase.Tests.Files.Signatures;

public class FileSignatureCheckerTests : TenantFixture
{
    private static readonly DateOnly Day = new(2026, 8, 21);

    private static readonly DateTimeOffset Timestamped = new(2025, 6, 1, 12, 0, 0, TimeSpan.Zero);

    private static readonly DateTime Now = new(2026, 10, 27, 9, 0, 0, DateTimeKind.Utc);

    private static readonly byte[] Pdf = "%PDF-1.4"u8.ToArray();

    private TestPki pki = null!;

    private IFileBlobStore blobs = null!;

    private MemoryCache cache = null!;

    [SetUp]
    public void SetUpChecker()
    {
        this.pki = TestPki.Create();
        this.blobs = Substitute.For<IFileBlobStore>();
        this.cache = new MemoryCache(new MemoryCacheOptions());
    }

    [TearDown]
    public void TearDownChecker()
    {
        this.cache.Dispose();
        this.pki.Dispose();
    }

    [Test]
    public async Task ACheckStoresTheFirstVerdictOfTheVersionItNames()
    {
        var act = await this.Tenant.AddAct(await this.Tenant.AddCase(Day), Day);
        var message = await this.Tenant.AddActFile(act, "zprava.zfo");
        var signed = await this.Tenant.AddActFile(act, "Smlouva.pdf.p7m");
        this.Serve(message, this.SealedMessage());
        this.Serve(signed, this.Sign(Pdf));

        await this.RunChecks(this.Check(message, FileSignatureCheckKind.DataMessage), this.Check(signed, FileSignatureCheckKind.Signers));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(await this.StoredVerification(this.Tenant.Context, message), Is.EqualTo(((DateTime?)Now, (bool?)true)), "a data message's seal is verified without its preview");
            Assert.That(await this.StoredVerification(this.Tenant.Context, signed), Is.EqualTo(((DateTime?)Now, (bool?)true)), "a signed file's signers are verified without its preview");
        }
    }

    [Test]
    public async Task ACheckReachesOnlyTheFilesOfTheTenantItCarries()
    {
        await using var other = await TestTenant.Create();
        var otherFile = await other.AddActFile(await other.AddAct(await other.AddCase(Day), Day), "cizi.pdf.p7m");
        var own = await this.Tenant.AddActFile(await this.Tenant.AddAct(await this.Tenant.AddCase(Day), Day), "Smlouva.pdf.p7m");
        this.Serve(otherFile, this.Sign(Pdf));
        this.Serve(own, this.Sign(Pdf));

        await this.RunChecks(this.Check(otherFile, FileSignatureCheckKind.Signers), this.Check(own, FileSignatureCheckKind.Signers));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(await this.StoredVerification(other.Context, otherFile), Is.EqualTo(((DateTime?)null, (bool?)null)), "the file id alone never reaches another tenant's file");
            Assert.That(await this.StoredVerification(this.Tenant.Context, own), Is.EqualTo(((DateTime?)Now, (bool?)true)));
        }
    }

    [Test]
    public async Task AFailedCheckLeavesTheChecksAfterIt()
    {
        var act = await this.Tenant.AddAct(await this.Tenant.AddCase(Day), Day);
        var failing = await this.Tenant.AddActFile(act, "Vadny.pdf.p7m");
        var good = await this.Tenant.AddActFile(act, "Smlouva.pdf.p7m");
        this.blobs.ReadFileBlob(failing.Versions.Single().StoragePath).Returns(static _ => throw new IOException("The disk failed."));
        this.Serve(good, this.Sign(Pdf));

        await this.RunChecks(this.Check(failing, FileSignatureCheckKind.Signers), this.Check(good, FileSignatureCheckKind.Signers));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(await this.StoredVerification(this.Tenant.Context, failing), Is.EqualTo(((DateTime?)null, (bool?)null)));
            Assert.That(await this.StoredVerification(this.Tenant.Context, good), Is.EqualTo(((DateTime?)Now, (bool?)true)), "a failed check is logged and the next one still runs");
        }
    }

    private async Task RunChecks(params FileSignatureCheck[] checks)
    {
        var channel = Channel.CreateUnbounded<FileSignatureCheck>();

        foreach (var check in checks)
            channel.Writer.TryWrite(check);

        channel.Writer.Complete();

        await using var services = this.Services();
        using var checker = new FileSignatureChecker(channel, services.GetRequiredService<IServiceScopeFactory>(), NullLogger<FileSignatureChecker>.Instance);

        await checker.StartAsync(CancellationToken.None);
        await checker.ExecuteTask!;
    }

    private ServiceProvider Services()
    {
        var revocation = new StubSignatureRevocation(SignatureRevocationStatus.NotRevoked);
        var time = new TestTimeProvider(Now);

        return new ServiceCollection()
            .AddScoped<IUserContext>(static _ => new StubUserContext())
            .AddScoped(static provider => TestDatabase.CreateMigrated(provider.GetRequiredService<IUserContext>()))
            .AddScoped<IDbSession>(static provider => new FixedDbSession(provider.GetRequiredService<ApplicationDbContext>()))
            .AddScoped<IFileSignatureReader>(provider => new FileSignatureReader(
                provider.GetRequiredService<IDbSession>(), this.blobs, this.pki.Trust, revocation, time, this.cache, NullLogger<FileSignatureReader>.Instance))
            .AddScoped<IFileSignerReader>(provider => new FileSignerReader(
                provider.GetRequiredService<IDbSession>(), this.blobs, this.pki.Trust, revocation, time, this.cache, NullLogger<FileSignerReader>.Instance))
            .BuildServiceProvider();
    }

    private FileSignatureCheck Check(FileAsset file, FileSignatureCheckKind kind)
    {
        return new FileSignatureCheck { TenantId = this.Tenant.UserContext.TenantId, UserId = this.Tenant.UserId, FileId = file.Id, Version = 1, Kind = kind };
    }

    private async Task<(DateTime?, bool?)> StoredVerification(ApplicationDbContext context, FileAsset file)
    {
        var versionId = file.Versions.Single().Id;
        var row = await context.FileVersions.AsNoTracking().SingleAsync(version => version.Id == versionId);

        return (row.SignatureVerified, row.SignatureValid);
    }

    private byte[] SealedMessage()
    {
        var seal = this.pki.IssueSeal(new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero), new DateTimeOffset(2030, 1, 1, 0, 0, 0, TimeSpan.Zero));

        return SealedZfo.Seal(SyntheticZfo.MessageXml(SyntheticZfo.Namespace, []), seal, this.pki.IssueTsa(), Timestamped);
    }

    private byte[] Sign(byte[] content)
    {
        var certificate = this.pki.IssueSeal(
            new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero),
            commonName: "Jan Testovací",
            policy: "0.4.0.194112.1.2");

        return SignedFile.Sign(content, detached: false, [certificate]);
    }

    private void Serve(FileAsset file, byte[] content)
    {
        this.blobs.ReadFileBlob(file.Versions.Single().StoragePath).Returns(_ => new MemoryStream(content, writable: false));
    }
}
