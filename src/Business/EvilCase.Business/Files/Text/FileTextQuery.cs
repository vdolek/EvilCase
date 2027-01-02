using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.Data.DbContexts;
using EvilBrains.EvilCase.Data.Entities;
using EvilBrains.EvilCase.Domain.Ai;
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
    /// Whether the text is a container stays as it is where null. Where a model is named, it makes the text or its one page.
    /// </summary>
    public static async Task<int> Requeue(
        this IQueryable<FileText> texts, Guid userId, bool? isContainer, AiModelTier? modelTier, int? page, DateTime now, CancellationToken token)
    {
        return await texts.ExecuteUpdateAsync(
            setters => setters
                .SetProperty(static text => text.State, FileTextState.Pending)
                .SetProperty(static text => text.Reason, (FileTextReason?)null)
                .SetProperty(static text => text.UserId, userId)
                .SetProperty(static text => text.IsContainer, text => isContainer ?? text.IsContainer)
                .SetProperty(static text => text.ModelTier, modelTier)
                .SetProperty(static text => text.Page, page)
                .SetProperty(static text => text.FinishedPages, (string?[]?)null)
                .SetProperty(static text => text.Attempts, 0)
                .SetProperty(static text => text.NextAttempt, now)
                .SetProperty(static text => text.LeasedUntil, (DateTime?)null),
            token);
    }

    /// <summary>
    /// The model that reads the tenant's PDFs and images; null while the AI assistant is off.
    /// </summary>
    public static async Task<AiModelTier?> ReadTranscriptionModel(this ApplicationDbContext context, CancellationToken token)
    {
        return await context.TenantAiSettings
            .Where(static settings => settings.IsEnabled)
            .Select(static settings => (AiModelTier?)settings.TranscriptionModel)
            .SingleOrDefaultAsync(token);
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
    /// The wording with a page of its text. The database cuts it, so its characters are whole ones and the rest stays there.
    /// </summary>
    public static async Task<FileTextWording?> ReadPage(this IQueryable<FileTextVersion> versions, IQueryable<User> users, int page, CancellationToken token)
    {
        return await versions
            .AsWordings(users, (page - 1) * FileLimits.TextPageLength)
            .SingleOrDefaultAsync(token);
    }

    public static IQueryable<FileTextVersionItem> AsItems(this IQueryable<FileTextVersion> versions, IQueryable<User> users)
    {
        return versions
            .AsWordings(users, start: 0)
            .Select(static wording => wording.Item);
    }

    private static IQueryable<FileTextWording> AsWordings(this IQueryable<FileTextVersion> versions, IQueryable<User> users, int start)
    {
        return versions.Join(
            users,
            static version => version.UserId,
            static user => user.Id,
            (version, user) => new FileTextWording
            {
                Item = new FileTextVersionItem
                {
                    Number = version.Number,
                    Source = version.Source,
                    Model = version.Model,
                    Length = version.Length,
                    Created = version.Created,
                    AuthorEmail = user.Email,
                    FlagReason = version.Screening == FileTextScreening.Flagged ? version.ScreeningReason : null,
                    IsCheckPending = version.Screening == FileTextScreening.Pending,
                },
                Text = version.Text.Substring(start, FileLimits.TextPageLength),
            });
    }

    /// <summary>
    /// Each text with what the lists show of its current wording.
    /// </summary>
    public static IQueryable<FileTextRow> AsRows(this IQueryable<FileText> texts)
    {
        return texts.Select(static text => new FileTextRow
        {
            Text = text,
            Number = text.Versions.Max(static wording => (int?)wording.Number),
            Source = text.Versions
                .OrderByDescending(static wording => wording.Number)
                .Select(static wording => (FileTextSource?)wording.Source)
                .FirstOrDefault(),
            Length = text.Versions
                .OrderByDescending(static wording => wording.Number)
                .Select(static wording => (int?)wording.Length)
                .FirstOrDefault(),
            FlagReason = text.Versions
                .OrderByDescending(static wording => wording.Number)
                .Select(static wording => wording.Screening == FileTextScreening.Flagged ? wording.ScreeningReason : null)
                .FirstOrDefault(),
        });
    }
}
