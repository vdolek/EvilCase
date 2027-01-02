using EvilBrains.EvilCase.Data.DbContexts;
using EvilBrains.EvilCase.Data.Entities;
using EvilBrains.EvilCase.Domain.Files;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilCase.Business.Files.Text;

internal static class FileTextWordings
{
    /// <summary>
    /// Adds the text as the next wording, for the caller to save; the current wording again adds nothing and is false. The
    /// caller has updated the row of the text in its transaction, which locks it, so no other wording takes the number.
    /// </summary>
    public static async Task<bool> AddWording(this ApplicationDbContext context, Guid fileTextId, string text, FileTextSource source, CancellationToken token)
    {
        var current = await context.FileTextVersions
            .AsNoTracking()
            .OfText(fileTextId)
            .Current()
            .SingleOrDefaultAsync(token);

        if (string.Equals(text, current?.Text, StringComparison.Ordinal))
            return false;

        context.FileTextVersions.Add(new FileTextVersion
        {
            FileTextId = fileTextId,
            Number = (current?.Number ?? 0) + 1,
            Text = text,
            Length = FileTextForm.Length(text),
            Source = source,
        });

        return true;
    }
}
