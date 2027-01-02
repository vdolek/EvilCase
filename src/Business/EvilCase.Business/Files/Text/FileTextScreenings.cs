using EvilBrains.EvilCase.Data.DbContexts;
using EvilBrains.EvilCase.Data.Entities;
using EvilBrains.EvilCase.Domain.Files;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilCase.Business.Files.Text;

/// <summary>
/// How the check of a wording taken from the queue ends. Nothing is written once the wording was taken from the run.
/// </summary>
internal static class FileTextScreenings
{
    /// <summary>
    /// Whether the tenant's new texts are checked.
    /// </summary>
    public static async Task<bool> IsScreeningOn(this ApplicationDbContext context, CancellationToken token)
    {
        return await context.TenantAiSettings
            .Where(static settings => settings.IsEnabled)
            .AnyAsync(static settings => settings.IsScreeningEnabled, token);
    }

    /// <summary>
    /// The wording as a new row keeps the result of a check it already has; otherwise it waits for one where the check is on.
    /// </summary>
    public static FileTextVersion RequestScreening(this FileTextVersion wording, bool isScreeningOn, DateTime now)
    {
        if (wording.Screening is FileTextScreening.Clean or FileTextScreening.Flagged or FileTextScreening.FlagRemoved)
            return wording;

        return wording with
        {
            Screening = isScreeningOn ? FileTextScreening.Pending : null,
            ScreeningDue = isScreeningOn ? now : null,
            ScreeningLeasedUntil = null,
            ScreeningAttempts = 0,
            CleanPieces = 0,
            Screened = null,
        };
    }

    public static async Task EndScreening(
        this IDbSession dbSession, FileTextVersion wording, FileTextScreening screening, string? reason, DateTime now, CancellationToken token)
    {
        await dbSession.Current.FileTextVersions
            .HeldBy(wording)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(static row => row.Screening, screening)
                    .SetProperty(static row => row.ScreeningReason, reason)
                    .SetProperty(static row => row.ScreeningDue, (DateTime?)null)
                    .SetProperty(static row => row.ScreeningLeasedUntil, (DateTime?)null)
                    .SetProperty(static row => row.Screened, now),
                token);
    }

    /// <summary>
    /// Leaves the wording in the queue for another run, with the pieces checked so far.
    /// </summary>
    public static async Task PutBack(this IDbSession dbSession, FileTextVersion wording, int attempts, DateTime due, CancellationToken token)
    {
        await dbSession.Current.FileTextVersions
            .HeldBy(wording)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(static row => row.CleanPieces, wording.CleanPieces)
                    .SetProperty(static row => row.ScreeningAttempts, attempts)
                    .SetProperty(static row => row.ScreeningDue, due)
                    .SetProperty(static row => row.ScreeningLeasedUntil, (DateTime?)null),
                token);
    }

    /// <summary>
    /// No waiting text of the tenant is checked before the moment.
    /// </summary>
    public static async Task ScheduleScreenings(this IDbSession dbSession, DateTime due, CancellationToken token)
    {
        await dbSession.Current.FileTextVersions
            .Where(static wording => wording.Screening == FileTextScreening.Pending)
            .ExecuteUpdateAsync(setters => setters.SetProperty(static wording => wording.ScreeningDue, due), token);
    }

    private static IQueryable<FileTextVersion> HeldBy(this IQueryable<FileTextVersion> wordings, FileTextVersion taken)
    {
        return wordings
            .Where(wording => wording.Id == taken.Id)
            .Where(static wording => wording.Screening == FileTextScreening.Pending)
            .Where(wording => wording.ScreeningLeasedUntil == taken.ScreeningLeasedUntil);
    }
}
