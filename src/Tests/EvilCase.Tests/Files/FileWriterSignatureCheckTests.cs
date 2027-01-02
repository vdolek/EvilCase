using System.Text;
using System.Threading.Channels;
using EvilBrains.EvilCase.Business.Files;
using EvilBrains.EvilCase.Business.Files.Signatures;
using EvilBrains.EvilCase.Business.Files.Text;
using EvilBrains.EvilCase.Tests.Data;
using EvilBrains.EvilCase.Tests.Files.Text;
using EvilBrains.EvilCase.Tests.Seeding;
using Microsoft.Extensions.Logging.Abstractions;

namespace EvilBrains.EvilCase.Tests.Files;

public class FileWriterSignatureCheckTests : TenantFixture
{
    private static readonly DateOnly Day = new(2026, 8, 21);

    private Channel<FileSignatureCheck> checks = null!;

    private FileWriter writer = null!;

    protected override bool AsHost => true;

    [SetUp]
    public void SetUpWriter()
    {
        this.checks = Channel.CreateUnbounded<FileSignatureCheck>();
        this.writer = new FileWriter(
            this.Tenant.Session,
            new FakeFileBlobStore(),
            this.Tenant.UserContext,
            this.checks,
            new FileTextQueue(this.Tenant.Session, new FileTextSignal(TestFileTextSettings.Default), this.Tenant.UserContext, TimeProvider.System),
            NullLogger<FileWriter>.Instance);
    }

    [Test]
    public async Task AnUploadedDataMessageIsQueuedForItsSealAsItsUploader()
    {
        var act = await this.Tenant.AddAct(await this.Tenant.AddCase(Day), Day);
        var colleague = await this.Tenant.AddUser();

        UploadedFile uploaded;

        using (this.Tenant.EnterAs(colleague.Id))
            uploaded = UnionAssert.Holds<UploadedFile>(await this.writer.UploadActFile(act.Id, Upload("zprava.zfo", "a"), CancellationToken.None));

        var expected = new FileSignatureCheck
        {
            TenantId = this.Tenant.UserContext.TenantId,
            UserId = colleague.Id,
            FileId = uploaded.File.FileId,
            Version = 1,
            Kind = FileSignatureCheckKind.DataMessage,
        };

        Assert.That(this.TakeQueued(), Is.EqualTo([expected]), "the check runs in the tenant and as the user of the upload");
    }

    [TestCase("Smlouva.pdf.p7m")]
    [TestCase("Smlouva.pdf.P7S")]
    [TestCase("Smlouva.PDF")]
    public async Task AnUploadedSignedFileIsQueuedForItsSigners(string fileName)
    {
        var act = await this.Tenant.AddAct(await this.Tenant.AddCase(Day), Day);

        var uploaded = UnionAssert.Holds<UploadedFile>(await this.writer.UploadActFile(act.Id, Upload(fileName, "a"), CancellationToken.None));

        Assert.That(this.TakeQueued(), Is.EqualTo([this.Check(uploaded.File.FileId, 1, FileSignatureCheckKind.Signers)]), "the extension decides the verification, ignoring case");
    }

    [Test]
    public async Task EveryStoredVersionIsQueuedAndAnUnchangedUploadIsNot()
    {
        var act = await this.Tenant.AddAct(await this.Tenant.AddCase(Day), Day);
        var uploaded = UnionAssert.Holds<UploadedFile>(await this.writer.UploadActFile(act.Id, Upload("Smlouva.pdf", "a"), CancellationToken.None));
        var fileId = uploaded.File.FileId;

        await this.writer.UploadFileVersion(fileId, Upload("Smlouva.pdf", "b"), CancellationToken.None);
        await this.writer.RestoreFileVersion(fileId, 1, CancellationToken.None);
        await this.writer.UploadActFile(act.Id, Upload("Smlouva.pdf", "a"), CancellationToken.None);

        Assert.That(
            this.TakeQueued().Select(static check => check.Version),
            Is.EqualTo([1, 2, 3]),
            "a new file, a new version and a restore each store a version to verify; an unchanged upload stores none");
    }

    [Test]
    public async Task AnUploadQueuesTheCurrentVersionOfTheDetachedSignatureOfItsName()
    {
        var @case = await this.Tenant.AddCase(Day);
        var act = await this.Tenant.AddAct(@case, Day);
        var otherAct = await this.Tenant.AddAct(@case, Day);
        var signature = UnionAssert.Holds<UploadedFile>(await this.writer.UploadActFile(act.Id, Upload("Potvrzeni.xml.P7S", "s1"), CancellationToken.None));
        await this.writer.UploadFileVersion(signature.File.FileId, Upload("Potvrzeni.xml.P7S", "s2"), CancellationToken.None);
        await this.writer.UploadActFile(otherAct.Id, Upload("Potvrzeni.xml.p7s", "o"), CancellationToken.None);
        this.TakeQueued();

        await this.writer.UploadActFile(act.Id, Upload("Potvrzeni.xml", "x"), CancellationToken.None);

        Assert.That(
            this.TakeQueued(),
            Is.EqualTo([this.Check(signature.File.FileId, 2, FileSignatureCheckKind.Signers)]),
            "the upload verifies the current version of the detached signature of its name on its own act; a file of no signed type is not verified itself");
    }

    [Test]
    public async Task ASignatureWhoseNameDiffersInCaseIsNotQueued()
    {
        var act = await this.Tenant.AddAct(await this.Tenant.AddCase(Day), Day);
        await this.writer.UploadActFile(act.Id, Upload("potvrzeni.xml.p7s", "s"), CancellationToken.None);
        this.TakeQueued();

        await this.writer.UploadActFile(act.Id, Upload("Potvrzeni.xml", "x"), CancellationToken.None);

        Assert.That(this.TakeQueued(), Is.Empty, "a detached signature signs only the file whose name its own repeats exactly");
    }

    private static FileUpload Upload(string fileName, string content)
    {
        return new FileUpload { FileName = fileName, MediaType = "application/octet-stream", Content = new MemoryStream(Encoding.UTF8.GetBytes(content)) };
    }

    private List<FileSignatureCheck> TakeQueued()
    {
        var queued = new List<FileSignatureCheck>();

        while (this.checks.Reader.TryRead(out var check))
            queued.Add(check);

        return queued;
    }

    private FileSignatureCheck Check(Guid fileId, int version, FileSignatureCheckKind kind)
    {
        return new FileSignatureCheck { TenantId = this.Tenant.UserContext.TenantId, UserId = this.Tenant.UserId, FileId = fileId, Version = version, Kind = kind };
    }
}
