using EvilBrains.EvilCase.Data.DbContexts;
using EvilBrains.EvilCase.Data.Entities;
using EvilBrains.EvilCase.Domain.Files;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilCase.Business.Files.Text;

/// <summary>
/// How a run over a text taken from the queue ends. Nothing is written once the text was taken from the run.
/// </summary>
internal static class FileTextRuns
{
    // Mirrors the length of FileText.PartName; the end of a longer name is its file.
    private const int MaxPartNameLength = 1024;

    /// <summary>
    /// Writes the outcome. A text already there outlives a run that made none, which leaves only its reason.
    /// </summary>
    public static async Task EndRun(this IDbSession dbSession, FileText text, FileTextOutcome outcome, DateTime now, CancellationToken token)
    {
        var context = dbSession.Current;
        var isPending = outcome.State == FileTextState.Pending;

        await using var transaction = await dbSession.BeginTransaction(token);

        var held = await context.FileTexts
            .HeldBy(text)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(static row => row.State, row => !isPending && row.Versions.Count > 0 ? FileTextState.Done : outcome.State)
                    .SetProperty(static row => row.Reason, outcome.Reason)
                    .SetProperty(static row => row.PageCount, row => outcome.PageCount ?? row.PageCount)
                    .SetProperty(static row => row.LeftOutParts, outcome.LeftOutParts)
                    .SetProperty(static row => row.ModelTier, outcome.ModelTier)
                    .SetProperty(static row => row.Page, outcome.Page)
                    .SetProperty(static row => row.FinishedPages, outcome.FinishedPages)
                    .SetProperty(static row => row.Attempts, 0)
                    .SetProperty(static row => row.NextAttempt, now)
                    .SetProperty(static row => row.LeasedUntil, (DateTime?)null),
                token);

        if (held == 0)
            return;

        if (outcome.Wording is { } wording)
            await context.AddWording(text.Id, text.Page is { } page ? await context.InCurrentText(text.Id, page, wording, token) : wording, now, token);

        await context.AddParts(text, outcome.Parts, now, token);
        await context.SaveChangesAsync(token);

        await transaction.CommitAsync(token);
    }

    /// <summary>
    /// Leaves the text in the queue for another run, with the pages finished so far.
    /// </summary>
    public static async Task PutBack(this IDbSession dbSession, FileText text, int attempts, DateTime nextAttempt, CancellationToken token)
    {
        await dbSession.Current.FileTexts
            .HeldBy(text)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(static row => row.PageCount, text.PageCount)
                    .SetProperty(static row => row.FinishedPages, text.FinishedPages)
                    .SetProperty(static row => row.Attempts, attempts)
                    .SetProperty(static row => row.NextAttempt, nextAttempt)
                    .SetProperty(static row => row.LeasedUntil, (DateTime?)null),
                token);
    }

    /// <summary>
    /// No text of the tenant that waits for a model is taken before the moment.
    /// </summary>
    public static async Task ScheduleTranscriptions(this IDbSession dbSession, DateTime nextAttempt, CancellationToken token)
    {
        await dbSession.Current.FileTexts
            .Where(static text => text.State == FileTextState.Pending)
            .Where(static text => text.ModelTier != null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(static text => text.NextAttempt, nextAttempt), token);
    }

    private static async Task<FileTextNewWording> InCurrentText(this ApplicationDbContext context, Guid fileTextId, int page, FileTextNewWording wording, CancellationToken token)
    {
        var current = await context.FileTextVersions
            .OfText(fileTextId)
            .Current()
            .Select(static version => version.Text)
            .SingleAsync(token);

        return wording with { Text = FileTextForm.ReplacePage(current, page, wording.Text) };
    }

    // The content of a version never changes, so a container read again finds its parts there.
    private static async Task AddParts(this ApplicationDbContext context, FileText container, IReadOnlyList<FilePart> parts, DateTime now, CancellationToken token)
    {
        if (parts.Count == 0)
            return;

        var known = await context.FileTexts
            .OfVersion(container.FileVersionId)
            .Select(static text => text.Part)
            .ToHashSetAsync(token);

        foreach (var part in parts)
        {
            var path = FilePartPath.Of(container.Part, part.Number);

            if (known.Contains(path))
                continue;

            context.FileTexts.Add(new FileText
            {
                FileVersionId = container.FileVersionId,
                Part = path,
                PartName = Named(part.Name),
                PartSizeBytes = part.SizeBytes,
                IsContainer = FileTextFormats.IsContainer(part.Name),
                WithoutModel = container.WithoutModel,
                NextAttempt = now,
            });
        }
    }

    private static string Named(string name)
    {
        var end = name[^Math.Min(name.Length, MaxPartNameLength)..];

        // The cut must not leave half a character.
        return char.IsLowSurrogate(end[0]) ? end[1..] : end;
    }
}
