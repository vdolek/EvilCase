using EvilBrains.EvilCase.Data.DbContexts;
using EvilBrains.EvilCase.Data.Entities;
using EvilBrains.EvilCase.Domain.Files;
using EvilBrains.EvilCase.Files;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EvilBrains.EvilCase.Business.Files.Text;

internal sealed class FileTextProcessor(IDbSession dbSession, IFileBlobStore blobStore, TimeProvider timeProvider, ILogger<FileTextProcessor> logger) : IFileTextProcessor
{
    public const int MaxAttempts = 5;

    private static readonly TimeSpan FirstDelay = TimeSpan.FromSeconds(30);

    public async Task ProcessFileText(FileText text, CancellationToken token)
    {
        // An attempt that took the whole process down left no trace but its count.
        if (text.Attempts > MaxAttempts)
        {
            await this.Store(text, FileTextOutcome.Unreadable(FileTextReason.RepeatedFailure), token);
            return;
        }

        try
        {
            await this.Store(text, await this.MakeText(text, token), token);
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !token.IsCancellationRequested)
        {
            logger.LogWarning(exception, "Attempt {Attempt} at text {FileTextId} failed", text.Attempts, text.Id);

            dbSession.Current.ChangeTracker.Clear();

            if (text.Attempts == MaxAttempts)
                await this.Store(text, FileTextOutcome.Unreadable(FileTextReason.RepeatedFailure), token);
            else
                await this.PutBack(text, token);
        }
    }

    private async Task<FileTextOutcome> MakeText(FileText text, CancellationToken token)
    {
        var version = await dbSession.Current.FileVersions
            .Include(static fileVersion => fileVersion.FileAsset)
            .AsNoTracking()
            .SingleOrDefaultAsync(fileVersion => fileVersion.Id == text.FileVersionId, token);

        // Deleted since it was taken; there is no row to write to either.
        if (version is null)
            return new FileTextOutcome { State = FileTextState.NoText };

        var format = FileTextFormats.Of(version.FileAsset!.FileName);

        if (format != FileTextFormat.None && version.SizeBytes > FileTextConverter.MaxBytes(format))
            return FileTextOutcome.Unreadable(FileTextReason.TooLarge);

        var content = format == FileTextFormat.None
            ? []
            : await blobStore.ReadFileBlobBytes(version.StoragePath, version.SizeBytes, token) ?? throw new IOException("The blob of the version is missing.");

        FileTextOutcome outcome;

        try
        {
            outcome = FileTextConverter.Convert(format, content);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // The parser's message can quote the document.
            logger.LogWarning("Version {FileVersionNumber} of file {FileAssetId} does not parse as its extension says", version.Number, version.FileAssetId);

            return FileTextOutcome.Unreadable(FileTextReason.Damaged);
        }

        if (format != FileTextFormat.PlainText && outcome.Text is { } transcript && FileTextForm.Check(transcript, pageCount: 0) is { } failure)
            throw new InvalidOperationException($"The conversion wrote a transcript that breaks the form: {failure}.");

        return outcome;
    }

    /// <summary>
    /// Writes the outcome unless the text was taken from this run meanwhile. A text already there outlives a run that made
    /// none, which leaves only its reason.
    /// </summary>
    private async Task Store(FileText text, FileTextOutcome outcome, CancellationToken token)
    {
        var context = dbSession.Current;

        await using var transaction = await dbSession.BeginTransaction(token);

        var held = await context.FileTexts
            .HeldBy(text)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(static row => row.State, row => row.Versions.Count > 0 ? FileTextState.Done : outcome.State)
                    .SetProperty(static row => row.Reason, outcome.Reason)
                    .SetProperty(static row => row.PageCount, row => outcome.PageCount ?? row.PageCount)
                    .SetProperty(static row => row.LeasedUntil, (DateTime?)null),
                token);

        if (held == 0)
            return;

        // The update above locks the row, so no other wording takes the next number.
        var current = await context.FileTextVersions
            .AsNoTracking()
            .OfText(text.Id)
            .Current()
            .SingleOrDefaultAsync(token);

        if (outcome.Text is { } made && !string.Equals(made, current?.Text, StringComparison.Ordinal))
        {
            context.FileTextVersions.Add(new FileTextVersion
            {
                FileTextId = text.Id,
                Number = (current?.Number ?? 0) + 1,
                Text = made,
                Length = FileTextForm.Length(made),
                Source = FileTextSource.File,
            });

            await context.SaveChangesAsync(token);
        }

        await transaction.CommitAsync(token);
    }

    private async Task PutBack(FileText text, CancellationToken token)
    {
        var nextAttempt = timeProvider.GetUtcNow().UtcDateTime + (FirstDelay * Math.Pow(2, text.Attempts - 1));

        await dbSession.Current.FileTexts
            .HeldBy(text)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(static row => row.NextAttempt, nextAttempt)
                    .SetProperty(static row => row.LeasedUntil, (DateTime?)null),
                token);
    }
}
