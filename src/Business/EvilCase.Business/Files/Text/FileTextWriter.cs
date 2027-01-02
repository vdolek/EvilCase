using EvilBrains.EvilCase.Data;
using EvilBrains.EvilCase.Data.DbContexts;
using EvilBrains.EvilCase.Data.Entities;
using EvilBrains.EvilCase.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilCase.Business.Files.Text;

internal sealed class FileTextWriter(IDbSession dbSession, IFileTextQueue queue, IUserContext userContext, TimeProvider timeProvider) : IFileTextWriter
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
}
