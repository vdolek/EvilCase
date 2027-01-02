using EvilBrains.EvilCase.Auth;
using EvilBrains.EvilCase.Business.Files.Links;
using EvilBrains.EvilCase.Data.DbContexts;
using EvilBrains.EvilCase.Data.Entities;
using EvilBrains.EvilCase.Domain.ApiTokens;
using EvilBrains.EvilCase.Domain.Files;
using EvilBrains.EvilCase.Tests.Auth;
using EvilBrains.EvilCase.Tests.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace EvilBrains.EvilCase.Tests.Files;

public class FileLinkWriterTests : TenantFixture
{
    private static readonly DateOnly Day = new(2026, 10, 30);

    private readonly TestTimeProvider time = new(new DateTime(2026, 10, 30, 12, 0, 0, DateTimeKind.Utc));

    private ApiToken apiToken = null!;

    private FileLinkWriter writer = null!;

    [SetUp]
    public async Task SetUpWriter()
    {
        this.apiToken = new ApiToken
        {
            UserId = this.Tenant.UserId,
            Name = "agent",
            Scope = ApiTokenScope.ReadWrite,
            TokenHash = ApiTokenValue.Hash(ApiTokenValue.Create()),
            Expires = this.time.UtcNow.AddDays(90),
        };

        this.Tenant.Context.ApiTokens.Add(this.apiToken);
        await this.Tenant.Context.SaveChangesAsync();

        this.writer = this.WriterOn(this.Tenant.Context);
    }

    [Test]
    public async Task ALinkIsSpentByItsFirstUse()
    {
        var act = await this.Tenant.AddAct(await this.Tenant.AddCase(Day), Day);
        var created = UnionAssert.Holds<CreatedFileLink>(await this.writer.CreateFileLink(new FileLinkTarget { Kind = FileLinkKind.ActUpload, TargetId = act.Id }, this.apiToken.Id, CancellationToken.None));

        await using var anonymous = TestDatabase.CreateMigrated(new StubUserContext());
        var anonymousWriter = this.WriterOn(anonymous);

        var first = UnionAssert.Holds<ConsumedFileLink>(await anonymousWriter.ConsumeFileLink(created.Secret, CancellationToken.None));
        var second = await anonymousWriter.ConsumeFileLink(created.Secret, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(created.Expires, Is.EqualTo(this.time.UtcNow.AddMinutes(10)), "a link is valid ten minutes");
            Assert.That(first.TenantId, Is.EqualTo(this.Tenant.UserContext.TenantId), "the use runs in the tenant that created the link, found before any tenant is known");
            Assert.That(first.UserId, Is.EqualTo(this.Tenant.UserId), "the use runs as the user that created the link");
            Assert.That(first.Kind, Is.EqualTo(FileLinkKind.ActUpload));
            Assert.That(first.TargetId, Is.EqualTo(act.Id));
            Assert.That(second.Value, Is.EqualTo(FileLinkConsumeFailure.NotFound), "a link is spent by its first use");
        }
    }

    [Test]
    public async Task TwoUsesAtOnceSpendTheLinkOnce()
    {
        var act = await this.Tenant.AddAct(await this.Tenant.AddCase(Day), Day);
        var created = UnionAssert.Holds<CreatedFileLink>(await this.writer.CreateFileLink(new FileLinkTarget { Kind = FileLinkKind.ActUpload, TargetId = act.Id }, this.apiToken.Id, CancellationToken.None));

        await using var one = TestDatabase.CreateMigrated(new StubUserContext());
        await using var two = TestDatabase.CreateMigrated(new StubUserContext());

        var uses = await Task.WhenAll(
            this.WriterOn(one).ConsumeFileLink(created.Secret, CancellationToken.None),
            this.WriterOn(two).ConsumeFileLink(created.Secret, CancellationToken.None));

        Assert.That(uses.Count(static use => use.Value is ConsumedFileLink), Is.EqualTo(1), "one statement finds and deletes the link, so only one of two concurrent uses gets it");
    }

    [Test]
    public async Task AnExpiredLinkIsRefused()
    {
        var act = await this.Tenant.AddAct(await this.Tenant.AddCase(Day), Day);
        var created = UnionAssert.Holds<CreatedFileLink>(await this.writer.CreateFileLink(new FileLinkTarget { Kind = FileLinkKind.ActUpload, TargetId = act.Id }, this.apiToken.Id, CancellationToken.None));

        this.time.Advance(TimeSpan.FromMinutes(10));
        var used = await this.writer.ConsumeFileLink(created.Secret, CancellationToken.None);

        Assert.That(used.Value, Is.EqualTo(FileLinkConsumeFailure.NotFound), "a link is never usable once expired, removed or not");
    }

    [Test]
    public async Task TheCleanupRemovesOnlyExpiredLinks()
    {
        var act = await this.Tenant.AddAct(await this.Tenant.AddCase(Day), Day);
        var older = UnionAssert.Holds<CreatedFileLink>(await this.writer.CreateFileLink(new FileLinkTarget { Kind = FileLinkKind.ActUpload, TargetId = act.Id }, this.apiToken.Id, CancellationToken.None));
        this.time.Advance(TimeSpan.FromMinutes(6));
        var newer = UnionAssert.Holds<CreatedFileLink>(await this.writer.CreateFileLink(new FileLinkTarget { Kind = FileLinkKind.ActUpload, TargetId = act.Id }, this.apiToken.Id, CancellationToken.None));
        this.time.Advance(TimeSpan.FromMinutes(5));

        await this.writer.DeleteExpiredFileLinks(CancellationToken.None);

        var remaining = await this.Tenant.Context.FileLinks
            .AsNoTracking()
            .Where(link => link.TargetId == act.Id)
            .Select(static link => link.Expires)
            .ToListAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(older.Expires, Is.LessThan(this.time.UtcNow));
            Assert.That(remaining, Is.EqualTo([newer.Expires]), "the cleanup removes the expired link and keeps the live one");
        }
    }

    [Test]
    public async Task ALinkToAnActOfAnotherTenantIsRefused()
    {
        await using var other = await TestTenant.Create();
        var otherAct = await other.AddAct(await other.AddCase(Day), Day);

        var created = await this.writer.CreateFileLink(new FileLinkTarget { Kind = FileLinkKind.ActUpload, TargetId = otherAct.Id }, this.apiToken.Id, CancellationToken.None);
        var stored = await this.Tenant.Context.FileLinks.CountAsync(link => link.TargetId == otherAct.Id);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(created.Value, Is.EqualTo(FileLinkCreateFailure.TargetNotFound), "a link reaches only a target of the caller's tenant");
            Assert.That(stored, Is.Zero, "a refused link writes no row");
        }
    }

    [Test]
    public async Task ADownloadLinkToAnUnknownVersionIsRefused()
    {
        var act = await this.Tenant.AddAct(await this.Tenant.AddCase(Day), Day);
        var file = await this.Tenant.AddActFile(act);

        var created = await this.writer.CreateFileLink(new FileLinkTarget { Kind = FileLinkKind.Download, TargetId = file.Id, Version = 2 }, this.apiToken.Id, CancellationToken.None);

        Assert.That(created.Value, Is.EqualTo(FileLinkCreateFailure.TargetNotFound));
    }

    [Test]
    public async Task ADownloadLinkNamesOnlyAPartTheVersionHas()
    {
        var act = await this.Tenant.AddAct(await this.Tenant.AddCase(Day), Day);
        var file = await this.Tenant.AddActFile(act, "zprava.zfo");
        var version = await this.Tenant.Context.FileVersions.SingleAsync(stored => stored.FileAssetId == file.Id);
        this.Tenant.Context.FileTexts.Add(new FileText { TenantId = version.TenantId, UserId = version.UserId, FileVersionId = version.Id, Part = "2/1", PartName = "smlouva.pdf", NextAttempt = DateTime.UtcNow });
        await this.Tenant.Context.SaveChangesAsync();

        var created = UnionAssert.Holds<CreatedFileLink>(
            await this.writer.CreateFileLink(new FileLinkTarget { Kind = FileLinkKind.Download, TargetId = file.Id, Part = "2/1" }, this.apiToken.Id, CancellationToken.None));
        var refused = await this.writer.CreateFileLink(new FileLinkTarget { Kind = FileLinkKind.Download, TargetId = file.Id, Part = "2/2" }, this.apiToken.Id, CancellationToken.None);

        await using var anonymous = TestDatabase.CreateMigrated(new StubUserContext());
        var consumed = UnionAssert.Holds<ConsumedFileLink>(await this.WriterOn(anonymous).ConsumeFileLink(created.Secret, CancellationToken.None));

        using (Assert.EnterMultipleScope())
        {
            Assert.That((consumed.Version, consumed.Part), Is.EqualTo(((int?)1, "2/1")), "the path holds only within the version it was listed for");
            Assert.That(refused.Value, Is.EqualTo(FileLinkCreateFailure.TargetNotFound));
        }
    }

    [Test]
    public async Task ATextUploadLinkHoldsTheVersionCurrentWhenItWasMade()
    {
        var act = await this.Tenant.AddAct(await this.Tenant.AddCase(Day), Day);
        var file = await this.Tenant.AddActFile(act);
        var created = UnionAssert.Holds<CreatedFileLink>(
            await this.writer.CreateFileLink(new FileLinkTarget { Kind = FileLinkKind.TextUpload, TargetId = file.Id }, this.apiToken.Id, CancellationToken.None));

        await using var anonymous = TestDatabase.CreateMigrated(new StubUserContext());
        var consumed = UnionAssert.Holds<ConsumedFileLink>(await this.WriterOn(anonymous).ConsumeFileLink(created.Secret, CancellationToken.None));

        Assert.That((consumed.Kind, consumed.Version, consumed.Part), Is.EqualTo((FileLinkKind.TextUpload, (int?)1, (string?)null)), "a text is never stored with a version it was not made from");
    }

    [Test]
    public async Task ASignedRevisionDownloadLinkKeepsItsVersionAndSignature()
    {
        var act = await this.Tenant.AddAct(await this.Tenant.AddCase(Day), Day);
        var file = await this.Tenant.AddActFile(act, "Smlouva.pdf");
        var created = UnionAssert.Holds<CreatedFileLink>(
            await this.writer.CreateFileLink(new FileLinkTarget { Kind = FileLinkKind.SignedRevisionDownload, TargetId = file.Id, Version = 1, Signature = 2 }, this.apiToken.Id, CancellationToken.None));

        await using var anonymous = TestDatabase.CreateMigrated(new StubUserContext());

        var consumed = UnionAssert.Holds<ConsumedFileLink>(await this.WriterOn(anonymous).ConsumeFileLink(created.Secret, CancellationToken.None));

        Assert.That((consumed.Kind, consumed.TargetId, consumed.Version, consumed.Signature), Is.EqualTo((FileLinkKind.SignedRevisionDownload, file.Id, (int?)1, (int?)2)));
    }

    [Test]
    public async Task TheRowHoldsOnlyTheHashOfTheSecret()
    {
        var act = await this.Tenant.AddAct(await this.Tenant.AddCase(Day), Day);
        var created = UnionAssert.Holds<CreatedFileLink>(await this.writer.CreateFileLink(new FileLinkTarget { Kind = FileLinkKind.ActUpload, TargetId = act.Id }, this.apiToken.Id, CancellationToken.None));

        var stored = await this.Tenant.Context.FileLinks
            .AsNoTracking()
            .SingleAsync(link => link.TargetId == act.Id);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(created.Secret, Has.Length.EqualTo(43), "the secret is 256 random bits in base64url");
            Assert.That(stored.SecretHash, Is.Not.EqualTo(created.Secret).And.Length.EqualTo(64), "the row stores the SHA-256 of the secret, never the secret");
        }
    }

    [Test]
    public async Task RevokingTheTokenTakesItsLinksAlong()
    {
        var act = await this.Tenant.AddAct(await this.Tenant.AddCase(Day), Day);
        var created = UnionAssert.Holds<CreatedFileLink>(await this.writer.CreateFileLink(new FileLinkTarget { Kind = FileLinkKind.ActUpload, TargetId = act.Id }, this.apiToken.Id, CancellationToken.None));

        await this.Tenant.Context.ApiTokens
            .Where(stored => stored.Id == this.apiToken.Id)
            .ExecuteDeleteAsync();

        var used = await this.writer.ConsumeFileLink(created.Secret, CancellationToken.None);

        Assert.That(used.Value, Is.EqualTo(FileLinkConsumeFailure.NotFound), "a revoked token's links stop working with it");
    }

    private FileLinkWriter WriterOn(ApplicationDbContext context)
    {
        return new FileLinkWriter(new FixedDbSession(context), this.Tenant.UserContext, this.time, NullLogger<FileLinkWriter>.Instance);
    }
}
