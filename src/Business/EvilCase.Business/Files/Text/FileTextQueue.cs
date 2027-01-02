using EvilBrains.EvilCase.Data.DbContexts;
using EvilBrains.EvilCase.Data.Entities;
using EvilBrains.EvilCase.Domain.Files;
using EvilBrains.EvilCase.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilCase.Business.Files.Text;

internal sealed class FileTextQueue(IDbSession dbSession, IFileTextSignal signal, IUserContext userContext, TimeProvider timeProvider) : IFileTextQueue
{
    /// <summary>
    /// How long a run holds its text; one interrupted by a crash is taken again after it.
    /// </summary>
    public static readonly TimeSpan Lease = TimeSpan.FromMinutes(10);

    /// <summary>
    /// A page can wait for the pages of other texts, each up to the time limit of a page.
    /// </summary>
    public static readonly TimeSpan TranscriptionLease = TimeSpan.FromHours(1);

    public async Task AddFileText(FileVersion version, string fileName, bool withoutModel, CancellationToken token)
    {
        var context = dbSession.Current;
        var now = timeProvider.GetUtcNow().UtcDateTime;

        var sameContentVersionId = await context.FileVersions
            .OfFile(version.FileAssetId)
            .Where(other => other.ContentHash == version.ContentHash)
            .Where(static other => other.Texts.Any(static text => text.Versions.Count > 0))
            .OrderByDescending(static other => other.Number)
            .Select(static other => (Guid?)other.Id)
            .FirstOrDefaultAsync(token);

        var texts = await context.FileTexts
            .AsNoTracking()
            .Where(text => text.FileVersionId == sameContentVersionId)
            .ToListAsync(token);

        // The older version can be deleted between the two reads.
        if (texts.Count == 0)
        {
            context.FileTexts.Add(new FileText { FileVersionId = version.Id, IsContainer = FileTextFormats.IsContainer(fileName), WithoutModel = withoutModel, NextAttempt = now });
            return;
        }

        var wordings = await context.FileTextVersions
            .AsNoTracking()
            .Where(wording => wording.FileText!.FileVersionId == sameContentVersionId)
            .Current()
            .ToDictionaryAsync(static wording => wording.FileTextId, token);

        var isScreeningOn = await context.IsScreeningOn(token);

        foreach (var text in texts)
        {
            // TenantId and UserId are stamped by UserWriteInterceptor.
            var copy = text with
            {
                Id = Guid.CreateVersion7(),
                UserId = Guid.Empty,
                FileVersionId = version.Id,
                WithoutModel = withoutModel,
                ModelTier = withoutModel ? null : text.ModelTier,
                Page = withoutModel ? null : text.Page,
                Attempts = 0,
                NextAttempt = now,
                LeasedUntil = null,
            };

            context.FileTexts.Add(copy);

            if (wordings.TryGetValue(text.Id, out var wording))
                context.FileTextVersions.Add((wording with { Id = Guid.CreateVersion7(), UserId = Guid.Empty, FileTextId = copy.Id, Number = 1 }).RequestScreening(isScreeningOn, now));
        }
    }

    public async Task RetryMissing(Guid fileId, string fileName, CancellationToken token)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var isContainer = FileTextFormats.IsContainer(fileName);

        var missing = dbSession.Current.FileTexts
            .Where(text => text.FileVersion!.FileAssetId == fileId)
            .Where(static text => text.Versions.Count == 0);

        var rows = await missing
            .OfPart("")
            .Requeue(userContext.UserId, isContainer, modelTier: null, page: null, now, token);

        // A part is read through the file, so a wrong name of the file took its text too.
        if (isContainer)
        {
            rows += await missing
                .Where(static text => text.Part != "")
                .Requeue(userContext.UserId, isContainer: null, modelTier: null, page: null, now, token);
        }

        if (rows > 0)
            signal.Set();
    }

    public void Wake()
    {
        signal.Set();
    }

    public async Task ResumeModelWork(CancellationToken token)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;

        await dbSession.ScheduleTranscriptions(now, token);
        await dbSession.ScheduleScreenings(now, token);

        signal.Set();
    }

    public async Task<FileText?> TakeNextFileText(FileTextWork work, CancellationToken token)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var isTranscription = work == FileTextWork.Transcription;
        var leasedUntil = now + (isTranscription ? TranscriptionLease : Lease);

        // One statement finds and holds the row, so two workers never take the same one.
        var taken = await dbSession.Current.FileTexts
            .FromSql(
                $"""
                UPDATE "FileTexts" SET "LeasedUntil" = {leasedUntil}, "Attempts" = "Attempts" + 1
                WHERE "Id" = (
                    SELECT "Id" FROM "FileTexts"
                    WHERE "State" = 'Pending' AND ("ModelTier" IS NOT NULL) = {isTranscription} AND "NextAttempt" <= {now} AND ("LeasedUntil" IS NULL OR "LeasedUntil" <= {now})
                    ORDER BY "IsContainer" DESC, "NextAttempt", "Id"
                    LIMIT 1
                    FOR UPDATE SKIP LOCKED)
                RETURNING *
                """)
            .IgnoreQueryFilters()
            .AsNoTracking()
            .ToListAsync(token);

        return taken.SingleOrDefault();
    }

    public async Task<FileTextVersion?> TakeNextScreening(CancellationToken token)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;

        var taken = await dbSession.Current.FileTextVersions
            .FromSql(
                $"""
                UPDATE "FileTextVersions" SET "ScreeningLeasedUntil" = {now + Lease}, "ScreeningAttempts" = "ScreeningAttempts" + 1
                WHERE "Id" = (
                    SELECT "Id" FROM "FileTextVersions"
                    WHERE "Screening" = 'Pending' AND "ScreeningDue" <= {now} AND ("ScreeningLeasedUntil" IS NULL OR "ScreeningLeasedUntil" <= {now})
                    ORDER BY "ScreeningDue", "Id"
                    LIMIT 1
                    FOR UPDATE SKIP LOCKED)
                RETURNING *
                """)
            .IgnoreQueryFilters()
            .AsNoTracking()
            .ToListAsync(token);

        return taken.SingleOrDefault();
    }
}
