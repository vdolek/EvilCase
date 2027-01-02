using System.Diagnostics;
using EvilBrains.EvilCase.Data.DbContexts;
using EvilBrains.EvilCase.Data.Entities;
using EvilBrains.EvilCase.Domain.Files;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EvilBrains.EvilCase.Business.Files.Text;

internal sealed class FileTextProcessor(
    IDbSession dbSession, IFileTextContentReader contents, IFileTextQueue queue, IOptions<FileTextSettings> settings, TimeProvider timeProvider, ILogger<FileTextProcessor> logger)
    : IFileTextProcessor
{
    private static readonly TimeSpan FirstDelay = TimeSpan.FromSeconds(30);

    private DateTime Now => timeProvider.GetUtcNow().UtcDateTime;

    public async Task ProcessFileText(FileText text, CancellationToken token)
    {
        // An attempt that took the whole process down left no trace but its count.
        if (text.Attempts > settings.Value.MaxAttempts)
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

            if (text.Attempts == settings.Value.MaxAttempts)
                await this.Store(text, FileTextOutcome.Unreadable(FileTextReason.RepeatedFailure), token);
            else
                await dbSession.PutBack(text, text.Attempts, this.Now + (FirstDelay * Math.Pow(2, text.Attempts - 1)), token);
        }
    }

    private async Task Store(FileText text, FileTextOutcome outcome, CancellationToken token)
    {
        await dbSession.EndRun(text, outcome, this.Now, token);

        if (outcome.State == FileTextState.Pending || outcome.Wording is not null)
            queue.Wake();
    }

    private async Task<FileTextOutcome> MakeText(FileText text, CancellationToken token)
    {
        return await contents.ReadContent(text, token) switch
        {
            FilePartContent content => FileTextFormats.IsForModel(content.FileName)
                ? await this.HandOver(text, content, token)
                : await this.Convert(text, content, token),
            FileTextOutcome outcome => outcome,
            _ => throw new UnreachableException(),
        };
    }

    private async Task<FileTextOutcome> Convert(FileText text, FilePartContent content, CancellationToken token)
    {
        var format = FileTextFormats.Of(content.FileName);
        var budget = text.IsContainer ? await this.ReadBudget(text, token) : new FilePartBudget(0, 0);

        FileTextOutcome outcome;

        try
        {
            outcome = FileTextFormats.IsContainer(content.FileName)
                ? FileContainer.Unpack(format, content.FileName, content.Content, budget)
                : FileTextConverter.Convert(format, content.Content);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return this.Damaged(text);
        }

        if (format != FileTextFormat.PlainText && outcome.Wording is { } wording && FileTextForm.Check(wording.Text, pageCount: 0) is { } failure)
            throw new InvalidOperationException($"The conversion wrote a transcript that breaks the form: {failure}.");

        return outcome;
    }

    // Only a model reads the format. What speaks against it is the reason the text is missing.
    private async Task<FileTextOutcome> HandOver(FileText text, FilePartContent content, CancellationToken token)
    {
        int? pageCount;

        try
        {
            pageCount = FileTextFormats.Of(content.FileName) == FileTextFormat.Pdf ? FileTextConverter.PdfPageCount(content.Content) : null;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return this.Damaged(text);
        }

        if (text.WithoutModel)
            return FileTextOutcome.NotTranscribed(FileTextReason.WithoutModel, pageCount);

        if (await dbSession.Current.ReadTranscriptionModel(token) is not { } tier)
            return FileTextOutcome.NotTranscribed(FileTextReason.AiDisabled, pageCount);

        if (pageCount > settings.Value.MaxPages)
            return FileTextOutcome.NotTranscribed(FileTextReason.TooManyPages, pageCount);

        return pageCount > settings.Value.AutomaticPages
            ? FileTextOutcome.NotTranscribed(FileTextReason.LongPdf, pageCount)
            : new FileTextOutcome { State = FileTextState.Pending, ModelTier = tier, PageCount = pageCount };
    }

    // The parser's message can quote the document, so it is not logged.
    private FileTextOutcome Damaged(FileText text)
    {
        logger.LogWarning("The file of text {FileTextId} does not parse as its extension says", text.Id);

        return FileTextOutcome.Unreadable(FileTextReason.Damaged);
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
}
