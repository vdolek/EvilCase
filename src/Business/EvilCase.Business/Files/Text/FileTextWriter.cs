using EvilBrains.EvilCase.Data;
using EvilBrains.EvilCase.Data.DbContexts;
using EvilBrains.EvilCase.Data.Entities;
using EvilBrains.EvilCase.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilCase.Business.Files.Text;

internal sealed class FileTextWriter(IDbSession dbSession, IFileTextQueue queue, IUserContext userContext, TimeProvider timeProvider) : IFileTextWriter
{
    public async Task<FileTextRequestOutcome> RequestFileText(Guid fileId, CancellationToken token)
    {
        var context = dbSession.Current;

        if (await context.FileVersions.ReadFileVersion(fileId, version: null, token) is not { } version)
            return FileTextRequestOutcome.FileNotFound;

        var now = timeProvider.GetUtcNow().UtcDateTime;

        var requeued = await context.FileTexts
            .OfVersion(version.Id)
            .OfFileItself()
            .Requeue(userContext.UserId, now, token);

        if (requeued == 0)
        {
            // Uploaded before texts were stored.
            context.FileTexts.Add(new FileText { FileVersionId = version.Id, NextAttempt = now });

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
}
