using EvilBrains.EvilCase.Data.DbContexts;
using EvilBrains.EvilCase.Data.Entities;
using EvilBrains.EvilCase.Domain.Files;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilCase.Business.Files.Text;

internal static class FileTextWordings
{
    /// <summary>
    /// Adds the text as the next wording, for the caller to save; the current wording again adds nothing and is false. The
    /// caller has updated the row of the text in its transaction, which locks it, so no other wording takes the number. The
    /// wording waits for the check for instructions meant for an AI where the tenant has it on; the caller wakes the queue.
    /// </summary>
    public static async Task<bool> AddWording(this ApplicationDbContext context, Guid fileTextId, FileTextNewWording wording, DateTime now, CancellationToken token)
    {
        var current = await context.FileTextVersions
            .AsNoTracking()
            .OfText(fileTextId)
            .Current()
            .SingleOrDefaultAsync(token);

        if (string.Equals(wording.Text, current?.Text, StringComparison.Ordinal))
            return false;

        var added = new FileTextVersion
        {
            FileTextId = fileTextId,
            Number = (current?.Number ?? 0) + 1,
            Text = wording.Text,
            Length = FileTextForm.Length(wording.Text),
            Source = wording.Source,
            Model = wording.Model,
            PromptVersion = wording.PromptVersion,
            Screening = wording.Restored?.Screening,
            ScreeningReason = wording.Restored?.ScreeningReason,
            Screened = wording.Restored?.Screened,
            FlagRemoved = wording.Restored?.FlagRemoved,
            FlagRemovedBy = wording.Restored?.FlagRemovedBy,
        };

        context.FileTextVersions.Add(added.RequestScreening(await context.IsScreeningOn(token), now));

        var failedPages = FileTextForm.CountFailedPages(wording.Text);

        await context.FileTexts
            .Where(row => row.Id == fileTextId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(static row => row.FailedPages, failedPages), token);

        return true;
    }
}
