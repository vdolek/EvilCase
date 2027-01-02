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

    // Mirrors the length of FileText.PartName; the end of a longer name is its file.
    private const int MaxPartNameLength = 1024;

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

        var fileName = version.FileAsset!.FileName;
        var fileFormat = FileTextFormats.Of(fileName);

        if (fileFormat == FileTextFormat.None || FileTextFormats.Of(text.PartName ?? fileName) == FileTextFormat.None)
            return new FileTextOutcome { State = FileTextState.NoText };

        if (version.SizeBytes > FileTextConverter.MaxBytes(fileFormat))
            return FileTextOutcome.Unreadable(FileTextReason.TooLarge);

        var blob = await blobStore.ReadFileBlobBytes(version.StoragePath, version.SizeBytes, token) ?? throw new IOException("The blob of the version is missing.");
        var budget = text.IsContainer ? await this.ReadBudget(text, token) : new FilePartBudget(0, 0);

        FileTextOutcome outcome;
        FileTextFormat format;

        try
        {
            if (FileContainer.ReadPartOrDefault(fileName, blob, text.Part) is not { } content)
                return FileTextOutcome.Unreadable(FileTextReason.Damaged);

            format = FileTextFormats.Of(content.FileName);

            if (content.Content.Length > FileTextConverter.MaxBytes(format))
                return FileTextOutcome.Unreadable(FileTextReason.TooLarge);

            outcome = FileTextFormats.IsContainer(content.FileName)
                ? FileContainer.Unpack(format, content.FileName, content.Content, budget)
                : FileTextConverter.Convert(format, content.Content);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // The parser's message can quote the document.
            logger.LogWarning("Part {Part} of version {FileVersionNumber} of file {FileAssetId} does not parse as its extension says", text.Part, version.Number, version.FileAssetId);

            return FileTextOutcome.Unreadable(FileTextReason.Damaged);
        }

        if (format != FileTextFormat.PlainText && outcome.Text is { } transcript && FileTextForm.Check(transcript, pageCount: 0) is { } failure)
            throw new InvalidOperationException($"The conversion wrote a transcript that breaks the form: {failure}.");

        return outcome;
    }

    // What the parts outside this container leave of the limits. A container at the last level is not unpacked.
    private async Task<FilePartBudget> ReadBudget(FileText container, CancellationToken token)
    {
        if (FilePartPath.Depth(container.Part) >= FilePartPath.MaxDepth)
            return new FilePartBudget(0, 0);

        var parts = await dbSession.Current.FileTexts
            .OfVersion(container.FileVersionId)
            .Where(static text => text.Part != "")
            .Select(static text => new { text.Part, text.PartSizeBytes })
            .ToListAsync(token);

        var others = parts
            .Where(part => !FilePartPath.IsInside(part.Part, container.Part))
            .ToList();

        return new FilePartBudget(
            Math.Max(0, FileContainer.MaxParts - others.Count),
            Math.Max(0, FileContainer.MaxPartBytes - others.Sum(static part => part.PartSizeBytes ?? 0)));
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
                    .SetProperty(static row => row.LeftOutParts, outcome.LeftOutParts)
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
        }

        await this.AddParts(text, outcome.Parts, token);
        await context.SaveChangesAsync(token);

        await transaction.CommitAsync(token);
    }

    // The content of a version never changes, so a container read again finds its parts there.
    private async Task AddParts(FileText container, IReadOnlyList<FilePart> parts, CancellationToken token)
    {
        if (parts.Count == 0)
            return;

        var context = dbSession.Current;

        var known = await context.FileTexts
            .OfVersion(container.FileVersionId)
            .Select(static text => text.Part)
            .ToHashSetAsync(token);

        var now = timeProvider.GetUtcNow().UtcDateTime;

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
