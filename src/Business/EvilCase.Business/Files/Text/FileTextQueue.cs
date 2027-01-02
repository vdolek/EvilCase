using EvilBrains.EvilCase.Data.DbContexts;
using EvilBrains.EvilCase.Data.Entities;
using EvilBrains.EvilCase.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilCase.Business.Files.Text;

internal sealed class FileTextQueue(IDbSession dbSession, IFileTextSignal signal, IUserContext userContext, TimeProvider timeProvider) : IFileTextQueue
{
    /// <summary>
    /// How long a run holds its text; one interrupted by a restart is taken again after it.
    /// </summary>
    public static readonly TimeSpan Lease = TimeSpan.FromMinutes(10);

    public async Task AddFileText(FileVersion version, CancellationToken token)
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
            context.FileTexts.Add(new FileText { FileVersionId = version.Id, NextAttempt = now });
            return;
        }

        var wordings = await context.FileTextVersions
            .AsNoTracking()
            .Where(wording => wording.FileText!.FileVersionId == sameContentVersionId)
            .Current()
            .ToDictionaryAsync(static wording => wording.FileTextId, token);

        foreach (var text in texts)
        {
            // TenantId and UserId are stamped by UserWriteInterceptor.
            var copy = text with { Id = Guid.CreateVersion7(), UserId = Guid.Empty, FileVersionId = version.Id, Attempts = 0, NextAttempt = now, LeasedUntil = null };

            context.FileTexts.Add(copy);

            if (wordings.TryGetValue(text.Id, out var wording))
                context.FileTextVersions.Add(wording with { Id = Guid.CreateVersion7(), UserId = Guid.Empty, FileTextId = copy.Id, Number = 1 });
        }
    }

    public async Task RetryMissing(Guid fileId, CancellationToken token)
    {
        var rows = await dbSession.Current.FileTexts
            .Where(text => text.FileVersion!.FileAssetId == fileId)
            .OfFileItself()
            .Where(static text => text.Versions.Count == 0)
            .Requeue(userContext.UserId, timeProvider.GetUtcNow().UtcDateTime, token);

        if (rows > 0)
            signal.Set();
    }

    public void Wake()
    {
        signal.Set();
    }

    public async Task<FileText?> TakeNextFileText(CancellationToken token)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var leasedUntil = now + Lease;

        // One statement finds and holds the row, so two workers never take the same one.
        var taken = await dbSession.Current.FileTexts
            .FromSql(
                $"""
                UPDATE "FileTexts" SET "LeasedUntil" = {leasedUntil}, "Attempts" = "Attempts" + 1
                WHERE "Id" = (
                    SELECT "Id" FROM "FileTexts"
                    WHERE "State" = 'Pending' AND "NextAttempt" <= {now} AND ("LeasedUntil" IS NULL OR "LeasedUntil" <= {now})
                    ORDER BY "NextAttempt", "Id"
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
