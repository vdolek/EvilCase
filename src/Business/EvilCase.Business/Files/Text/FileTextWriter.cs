using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.Data;
using EvilBrains.EvilCase.Data.DbContexts;
using EvilBrains.EvilCase.Data.Entities;
using EvilBrains.EvilCase.Domain.Files;
using EvilBrains.EvilCase.Domain.Users;
using EvilBrains.EvilCase.Files;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilCase.Business.Files.Text;

internal sealed class FileTextWriter(IDbSession dbSession, IFileTextQueue queue, IFileBlobStore blobStore, IUserContext userContext, TimeProvider timeProvider)
    : IFileTextWriter
{
    public async Task<FileTextRequestOutcome> RequestFileText(Guid fileId, string part, CancellationToken token)
    {
        var context = dbSession.Current;

        if (await context.FileVersions.ReadFileVersion(fileId, version: null, token) is not { } version)
            return FileTextRequestOutcome.FileNotFound;

        var now = timeProvider.GetUtcNow().UtcDateTime;

        var texts = context.FileTexts
            .OfVersion(version.Id)
            .OfPart(part);

        var partName = await texts.Select(static text => text.PartName).FirstOrDefaultAsync(token);
        var isContainer = FileTextFormats.IsContainer(partName ?? version.FileAsset!.FileName);

        var requeued = await texts.Requeue(userContext.UserId, isContainer, now, token);

        if (requeued == 0 && part.Length > 0)
            return FileTextRequestOutcome.PartNotFound;

        if (requeued == 0)
        {
            // Uploaded before texts were stored.
            context.FileTexts.Add(new FileText { FileVersionId = version.Id, IsContainer = isContainer, NextAttempt = now });

            try
            {
                await context.SaveChangesAsync(token);
            }
            catch (DbUpdateException exception) when (exception.IsUniqueViolation())
            {
                // Another request added the row first, so the text waits.
                context.ChangeTracker.Clear();
            }
        }

        queue.Wake();

        return FileTextRequestOutcome.Queued;
    }

    public async Task<FileTextWriteResult> WriteFileText(Guid fileId, int? version, string part, string text, FileTextSource source, CancellationToken token)
    {
        var written = text
            .TrimStart('\uFEFF')
            .Replace("\r\n", "\n", StringComparison.Ordinal);

        if (string.IsNullOrWhiteSpace(written))
            return FileTextWriteFailure.Empty;

        if (written.Length > FileLimits.MaxTextLength)
            return FileTextWriteFailure.TooLong;

        var (target, refusal) = await this.FindTarget(fileId, version, part, token);

        if (target is null)
            return refusal;

        var pageCount = target.Format == FileTextFormat.Pdf ? target.PageCount : 0;

        // The run that counts the pages has not come yet.
        if (pageCount is null)
        {
            pageCount = await this.CountPages(target, part, token);
            target = target with { PageCount = pageCount };
        }

        if (FileTextForm.Check(written, pageCount) is { } failure)
            return new FileTextFormProblem(failure, pageCount);

        return await this.Save(target, written, source, token);
    }

    public async Task<FileTextWriteResult> RestoreFileText(Guid fileId, string part, int textVersion, CancellationToken token)
    {
        var (target, refusal) = await this.FindTarget(fileId, version: null, part, token);

        if (target is null)
            return refusal;

        var restored = await dbSession.Current.FileTextVersions
            .AsNoTracking()
            .Where(version => version.FileTextId == target.FileTextId)
            .SingleOrDefaultAsync(version => version.Number == textVersion, token);

        return restored is null
            ? FileTextWriteFailure.TextVersionNotFound
            : await this.Save(target, restored.Text, restored.Source, token);
    }

    private async Task<(Target? Target, FileTextWriteFailure Refusal)> FindTarget(Guid fileId, int? version, string part, CancellationToken token)
    {
        var context = dbSession.Current;

        if (await context.FileVersions.ReadFileVersion(fileId, version: null, token) is not { } current)
            return (null, FileTextWriteFailure.FileNotFound);

        if (version is { } expected && expected != current.Number)
            return (null, FileTextWriteFailure.VersionNotCurrent);

        var text = await context.FileTexts
            .AsNoTracking()
            .OfVersion(current.Id)
            .OfPart(part)
            .SingleOrDefaultAsync(token);

        if (text is null && part.Length > 0)
            return (null, FileTextWriteFailure.PartNotFound);

        var format = FileTextFormats.Of(text?.PartName ?? current.FileAsset!.FileName);

        return format == FileTextFormat.PlainText
            ? (null, FileTextWriteFailure.TextFile)
            : (new Target(current, text?.Id, format, text?.PageCount), default);
    }

    private async Task<FileTextWriteResult> Save(Target target, string text, FileTextSource source, CancellationToken token)
    {
        var context = dbSession.Current;

        // Uploaded before texts were stored. Without its parts known, a container takes no text.
        if (target.FileTextId is null && FileTextFormats.IsContainer(target.Format))
            return FileTextWriteFailure.NotUnpacked;

        var fileTextId = target.FileTextId ?? await this.AddRow(target.Version.Id, token);

        await using var transaction = await dbSession.BeginTransaction(token);

        // Takes the row from a run under way. A container being unpacked stays with its run, which adds its parts.
        var rows = await context.FileTexts
            .Where(row => row.Id == fileTextId)
            .Where(static row => !(row.IsContainer && row.State == FileTextState.Pending))
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(static row => row.State, FileTextState.Done)
                    .SetProperty(static row => row.Reason, (FileTextReason?)null)
                    .SetProperty(static row => row.PageCount, row => target.PageCount ?? row.PageCount)
                    .SetProperty(static row => row.LeasedUntil, (DateTime?)null),
                token);

        if (rows == 0)
            return FileTextWriteFailure.NotUnpacked;

        var isNew = await context.AddWording(fileTextId, text, source, token);
        await context.SaveChangesAsync(token);
        await transaction.CommitAsync(token);

        var item = await context.FileTextVersions
            .OfText(fileTextId)
            .Current()
            .AsItems(context.Users)
            .SingleAsync(token);

        return new WrittenFileText(target.Version.Number, item, isNew);
    }

    /// <summary>
    /// The row of a version uploaded before texts were stored; another request may add it first.
    /// </summary>
    private async Task<Guid> AddRow(Guid fileVersionId, CancellationToken token)
    {
        var context = dbSession.Current;
        var added = new FileText { FileVersionId = fileVersionId, State = FileTextState.NotTranscribed, Reason = FileTextReason.WithoutModel, NextAttempt = timeProvider.GetUtcNow().UtcDateTime };

        context.FileTexts.Add(added);

        try
        {
            await context.SaveChangesAsync(token);

            return added.Id;
        }
        catch (DbUpdateException exception) when (exception.IsUniqueViolation())
        {
            context.ChangeTracker.Clear();

            return await context.FileTexts
                .OfVersion(fileVersionId)
                .OfPart("")
                .Select(static text => text.Id)
                .SingleAsync(token);
        }
    }

    // Null where the content is no readable PDF, so the text is checked only for the order of its pages.
    private async Task<int?> CountPages(Target target, string part, CancellationToken token)
    {
        var version = target.Version;

        if (await blobStore.ReadFileBlobBytes(version.StoragePath, version.SizeBytes, token) is not { } blob)
            return null;

        try
        {
            return FileContainer.ReadPartOrDefault(version.FileAsset!.FileName, blob, part) is { } pdf ? FileTextConverter.PdfPageCount(pdf.Content) : null;
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            return null;
        }
    }

    private sealed record Target(FileVersion Version, Guid? FileTextId, FileTextFormat Format, int? PageCount);
}
