using EvilBrains.EvilCase.Ai;
using EvilBrains.EvilCase.Business.Ai;
using EvilBrains.EvilCase.Data.DbContexts;
using EvilBrains.EvilCase.Data.Entities;
using EvilBrains.EvilCase.Domain.Ai;
using EvilBrains.EvilCase.Domain.Files;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EvilBrains.EvilCase.Business.Files.Text;

internal sealed class FileTextScreener(
    IDbSession dbSession, IAiService ai, IOptions<FileTextSettings> settings, TimeProvider timeProvider, ILogger<FileTextScreener> logger) : IFileTextScreener
{
    /// <summary>
    /// A longer text goes back to the queue after them, so that the others get their turn.
    /// </summary>
    internal const int PiecesPerRun = 10;

    // The pieces of a run fit in its lease.
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(50);

    private DateTime Now => timeProvider.GetUtcNow().UtcDateTime;

    public async Task ScreenText(FileTextVersion wording, CancellationToken token)
    {
        // An attempt that took the whole process down left no trace but its count.
        if (wording.ScreeningAttempts > settings.Value.MaxAttempts || !await dbSession.Current.IsScreeningOn(token))
        {
            await this.Store(wording, FileTextScreening.NotScreened);
            return;
        }

        try
        {
            using var client = await ai.CreateClient(AiPurpose.TextScreening, AiModelTier.Fast, token);

            var pieces = TextScreening.Pieces(wording.Text)
                .Skip(wording.CleanPieces)
                .Take(PiecesPerRun)
                .ToList();

            foreach (var piece in pieces)
            {
                // One finding is enough, so the rest of the text is not paid for.
                if (await FindInstruction(client, piece, token) is { } finding)
                {
                    await this.Store(wording, FileTextScreening.Flagged, finding);
                    return;
                }

                wording = wording with { CleanPieces = wording.CleanPieces + 1, ScreeningAttempts = 1 };
            }

            if (pieces.Count < PiecesPerRun)
                await this.Store(wording, FileTextScreening.Clean);
            else
                await dbSession.PutBack(wording, attempts: 0, this.Now, CancellationToken.None);
        }
        catch (AiRefusedException exception)
        {
            await this.Postpone(wording, exception.Refusal == AiRefusal.CapReached ? ModelRetry.CapDelay : ModelRetry.StopDelay);
        }
        catch (AiProviderException exception) when (exception.Failure is AiProviderFailure.KeyRejected or AiProviderFailure.SpendLimitReached or AiProviderFailure.ModelNotFound)
        {
            await this.Postpone(wording, ModelRetry.StopDelay);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            await dbSession.PutBack(wording, wording.ScreeningAttempts - 1, this.Now, CancellationToken.None);
        }
        catch (Exception exception)
        {
            // The message alone: what the provider itself answered can quote the text.
            logger.LogWarning("Attempt {Attempt} at the check of text version {FileTextVersionId} failed: {Failure}", wording.ScreeningAttempts, wording.Id, exception.Message);

            // The provider rejects the same request again.
            if (exception is AiProviderException { Failure: AiProviderFailure.RequestRejected } || wording.ScreeningAttempts >= settings.Value.MaxAttempts)
                await this.Store(wording, FileTextScreening.NotScreened);
            else
                await dbSession.PutBack(wording, wording.ScreeningAttempts, this.Now + ModelRetry.DelayAfter(wording.ScreeningAttempts), CancellationToken.None);
        }
    }

    private static async Task<string?> FindInstruction(IChatClient client, string piece, CancellationToken token)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(token);
        limit.CancelAfter(Timeout);

        return TextScreening.ReadFinding(await client.GetResponseAsync(TextScreening.Messages(piece), TextScreening.Options(), limit.Token));
    }

    // Every other text of the tenant would meet the same answer.
    private async Task Postpone(FileTextVersion wording, TimeSpan delay)
    {
        var nextAttempt = this.Now + delay;

        await dbSession.PutBack(wording, wording.ScreeningAttempts - 1, nextAttempt, CancellationToken.None);
        await dbSession.ScheduleScreenings(nextAttempt, CancellationToken.None);
    }

    // Stored even while the application stops: the call is paid for.
    private async Task Store(FileTextVersion wording, FileTextScreening screening, string? reason = null)
    {
        await dbSession.EndScreening(wording, screening, reason, this.Now, CancellationToken.None);
    }
}
