using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.Data.Entities;
using EvilBrains.EvilCase.Domain.Files;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilCase.Business.Files.Text;

internal static class FileTextQuery
{
    public static IQueryable<FileText> OfVersion(this IQueryable<FileText> texts, Guid fileVersionId)
    {
        return texts.Where(text => text.FileVersionId == fileVersionId);
    }

    /// <summary>
    /// The text of the part, of the file itself where the path is empty.
    /// </summary>
    public static IQueryable<FileText> OfPart(this IQueryable<FileText> texts, string part)
    {
        return texts.Where(text => text.Part == part);
    }

    /// <summary>
    /// The row only while the run that took it still holds it: another wording or a new run takes it away.
    /// </summary>
    public static IQueryable<FileText> HeldBy(this IQueryable<FileText> texts, FileText taken)
    {
        return texts
            .Where(text => text.Id == taken.Id)
            .Where(static text => text.State == FileTextState.Pending)
            .Where(text => text.LeasedUntil == taken.LeasedUntil);
    }

    /// <summary>
    /// Lets the worker make the texts again as the user; a run under way loses them. Returns how many.
    /// Whether the text is a container stays as it is where null.
    /// </summary>
    public static async Task<int> Requeue(this IQueryable<FileText> texts, Guid userId, bool? isContainer, DateTime now, CancellationToken token)
    {
        return await texts.ExecuteUpdateAsync(
            setters => setters
                .SetProperty(static text => text.State, FileTextState.Pending)
                .SetProperty(static text => text.Reason, (FileTextReason?)null)
                .SetProperty(static text => text.UserId, userId)
                .SetProperty(static text => text.IsContainer, text => isContainer ?? text.IsContainer)
                .SetProperty(static text => text.Attempts, 0)
                .SetProperty(static text => text.NextAttempt, now)
                .SetProperty(static text => text.LeasedUntil, (DateTime?)null),
            token);
    }

    public static IQueryable<FileTextVersion> OfText(this IQueryable<FileTextVersion> versions, Guid fileTextId)
    {
        return versions.Where(version => version.FileTextId == fileTextId);
    }

    /// <summary>
    /// The wording of the number, or the current one where none is named.
    /// </summary>
    public static IQueryable<FileTextVersion> Numbered(this IQueryable<FileTextVersion> versions, int? number)
    {
        return number is { } named ? versions.Where(version => version.Number == named) : versions.Current();
    }

    public static IQueryable<FileTextVersion> Current(this IQueryable<FileTextVersion> versions)
    {
        return versions.Where(static version => version.Number == version.FileText!.Versions.Max(static other => other.Number));
    }

    /// <summary>
    /// The database cuts the page, so its characters are whole ones and the rest of the text stays there.
    /// </summary>
    public static async Task<FileTextWording?> ReadPage(this IQueryable<FileTextVersion> versions, IQueryable<User> users, int page, CancellationToken token)
    {
        var start = (page - 1) * FileLimits.TextPageLength;

        return await versions
            .Join(
                users,
                static version => version.UserId,
                static user => user.Id,
                (version, user) => new FileTextWording
                {
                    Item = new FileTextVersionItem
                    {
                        Number = version.Number,
                        Source = version.Source,
                        Length = version.Length,
                        Created = version.Created,
                        AuthorEmail = user.Email,
                    },
                    Text = version.Text.Substring(start, FileLimits.TextPageLength),
                })
            .SingleOrDefaultAsync(token);
    }
}
