using System.Diagnostics;
using EvilBrains.EvilCase.Ai;
using EvilBrains.EvilCase.Business.Ai;
using EvilBrains.EvilCase.Data.DbContexts;
using EvilBrains.EvilCase.Data.Entities;
using EvilBrains.EvilCase.Domain.Ai;
using EvilBrains.EvilCase.Domain.Files;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EvilBrains.EvilCase.Business.Files.Text;

internal sealed class FileTranscriber(
    IDbSession dbSession,
    IFileTextContentReader contents,
    IAiService ai,
    IPageTranscriber pages,
    IOptions<FileTextSettings> settings,
    TimeProvider timeProvider,
    ILogger<FileTranscriber> logger) : IFileTranscriber
{
    // 1, 4, 16 and 64 minutes: an outage of an hour costs no text.
    private static readonly TimeSpan FirstDelay = TimeSpan.FromMinutes(1);

    // How often a tenant at its cap looks whether a new period or a higher cap let it on.
    private static readonly TimeSpan CapDelay = TimeSpan.FromMinutes(5);

    private static readonly TimeSpan StopDelay = TimeSpan.FromHours(1);

    private DateTime Now => timeProvider.GetUtcNow().UtcDateTime;

    public async Task TranscribePages(FileText text, CancellationToken token)
    {
        // An attempt that took the whole process down left no trace but its count.
        if (text.Attempts > settings.Value.MaxAttempts)
        {
            await this.GiveUp(text, model: null, token);
            return;
        }

        try
        {
            await this.Transcribe(text, token);
        }
        catch (AiRefusedException exception)
        {
            await this.Stop(text, exception.Refusal);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            await dbSession.PutBack(text, text.Attempts - 1, this.Now, CancellationToken.None);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Attempt {Attempt} at text {FileTextId} failed", text.Attempts, text.Id);

            dbSession.Current.ChangeTracker.Clear();

            await this.TryLater(text, model: null);
        }
    }

    private async Task Transcribe(FileText text, CancellationToken token)
    {
        using var client = await ai.CreateClient(AiPurpose.FileTranscription, text.ModelTier ?? throw new UnreachableException(), token);

        await (await contents.ReadContent(text, token) switch
        {
            FilePartContent content => this.TranscribeContent(text, content, client, token),
            FileTextOutcome outcome => this.Store(text, outcome),
            _ => throw new UnreachableException(),
        });
    }

    private async Task TranscribeContent(FileText text, FilePartContent content, IChatClient client, CancellationToken token)
    {
        using var source = this.OpenOrDefault(text, content);

        if (source is null || source.Count == 0)
        {
            await this.Store(text, FileTextOutcome.Unreadable(FileTextReason.Damaged));
            return;
        }

        if (source.Count > settings.Value.MaxPages)
        {
            await this.Store(text, FileTextOutcome.NotTranscribed(FileTextReason.TooManyPages, source.Count));
            return;
        }

        var run = text with { PageCount = source.IsPdf ? source.Count : null, FinishedPages = text.FinishedPages ?? new string?[source.Count] };

        await this.TranscribeNext(run, client, source, token);
    }

    private async Task TranscribeNext(FileText text, IChatClient client, PageSource source, CancellationToken token)
    {
        var model = client.GetService<ChatClientMetadata>()?.DefaultModelId;

        var failures = await Task.WhenAll(
            WaitingPages(text)
                .Take(settings.Value.ConcurrentPages)
                .Select(async page => await this.TranscribePage(text, client, source, page, token)));

        // Everything from here is stored even while the application stops: the pages are paid for.
        if (!WaitingPages(text).Any())
            await this.Store(text, Outcome(text, model));
        else if (failures.OfType<AiRefusedException>().FirstOrDefault() is { } refused)
            await this.Stop(text, refused.Refusal);
        else if (failures.OfType<AiProviderException>().Any(static failure => failure.Failure is AiProviderFailure.KeyRejected or AiProviderFailure.SpendLimitReached))
            await this.Postpone(text, StopDelay);
        else if (failures.OfType<AiProviderException>().Any(static failure => failure.Failure == AiProviderFailure.ModelNotFound))
            await this.Store(text, FileTextOutcome.NotTranscribed(FileTextReason.ModelUnavailable, text.PageCount).Keeping(text));
        else if (token.IsCancellationRequested)
            await dbSession.PutBack(text, text.Attempts - 1, this.Now, CancellationToken.None);
        else if (failures.Contains(value: null))
            await dbSession.PutBack(text, attempts: 0, this.Now, CancellationToken.None);
        else
            await this.TryLater(text, model);
    }

    /// <summary>
    /// Keeps the transcript in the finished pages of the text; returns the failure where there is none.
    /// </summary>
    private async Task<Exception?> TranscribePage(FileText text, IChatClient client, PageSource source, int page, CancellationToken token)
    {
        try
        {
            text.FinishedPages![page - 1] = await pages.TranscribePage(client, source, page, token);

            return null;
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            // Whatever it is, the pages made beside it are paid for.
            logger.LogWarning("Page {Page} of text {FileTextId} waits for another attempt: {Failure}", page, text.Id, exception.Message);

            return exception;
        }
    }

    private PageSource? OpenOrDefault(FileText text, FilePartContent content)
    {
        try
        {
            return PageSource.Open(FileTextFormats.Of(content.FileName), content.Content);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            // The parser's message can quote the document.
            logger.LogWarning("The file of text {FileTextId} does not parse as its extension says", text.Id);

            return null;
        }
    }

    private async Task Stop(FileText text, AiRefusal refusal)
    {
        await (refusal switch
        {
            AiRefusal.CapReached => this.Postpone(text, CapDelay),
            AiRefusal.Disabled => this.Store(text, FileTextOutcome.NotTranscribed(FileTextReason.AiDisabled, text.PageCount).Keeping(text)),
            AiRefusal.KeyMissing or AiRefusal.ModelNotOffered => this.Store(text, FileTextOutcome.NotTranscribed(FileTextReason.ModelUnavailable, text.PageCount).Keeping(text)),
            _ => throw new UnreachableException(),
        });
    }

    // Every other text of the tenant would meet the same answer.
    private async Task Postpone(FileText text, TimeSpan delay)
    {
        var nextAttempt = this.Now + delay;

        await dbSession.PutBack(text, text.Attempts - 1, nextAttempt, CancellationToken.None);
        await dbSession.ScheduleTranscriptions(nextAttempt, CancellationToken.None);
    }

    private async Task TryLater(FileText text, string? model)
    {
        if (text.Attempts >= settings.Value.MaxAttempts)
            await this.GiveUp(text, model, CancellationToken.None);
        else
            await dbSession.PutBack(text, text.Attempts, this.Now + (FirstDelay * Math.Pow(4, text.Attempts - 1)), CancellationToken.None);
    }

    // The pages there are make the text, unless there is none or they would replace a whole one.
    private async Task GiveUp(FileText text, string? model, CancellationToken token)
    {
        var hasPages = text.FinishedPages?.Any(static page => page is not null and not FileTextForm.FailedPage) == true;

        var outcome = hasPages && !await dbSession.Current.FileTextVersions.OfText(text.Id).AnyAsync(token)
            ? Outcome(text, model)
            : FileTextOutcome.Unreadable(FileTextReason.RepeatedFailure).Keeping(text);

        await dbSession.EndRun(text, outcome, this.Now, token);
    }

    private async Task Store(FileText text, FileTextOutcome outcome)
    {
        await dbSession.EndRun(text, outcome, this.Now, CancellationToken.None);
    }

    private static IEnumerable<int> WaitingPages(FileText text)
    {
        var finished = text.FinishedPages!;

        return Enumerable
            .Range(1, finished.Length)
            .Where(number => text.Page is null || text.Page == number)
            .Where(number => finished[number - 1] is null);
    }

    // A page that was not finished counts as failed.
    private static FileTextOutcome Outcome(FileText text, string? model)
    {
        var finished = text.FinishedPages!;

        string[] made = text.Page is { } page
            ? [finished[page - 1] ?? FileTextForm.FailedPage]
            : [.. finished.Select(static transcript => transcript ?? FileTextForm.FailedPage)];

        if (made.All(static transcript => string.Equals(transcript, FileTextForm.FailedPage, StringComparison.Ordinal)))
            return FileTextOutcome.Unreadable(FileTextReason.NotTranscribable) with { PageCount = text.PageCount };

        // A page made again can turn out empty; only a whole file without a text has none.
        if (text.Page is null && made.All(string.IsNullOrWhiteSpace))
            return new FileTextOutcome { State = FileTextState.NoText, PageCount = text.PageCount };

        return new FileTextOutcome
        {
            State = FileTextState.Done,
            PageCount = text.PageCount,
            Wording = new FileTextNewWording
            {
                Text = text.Page is not null || text.PageCount is null ? made.Single() : FileTextForm.OfPages(made),
                Source = FileTextSource.Model,
                Model = model,
                PromptVersion = PageTranscription.PromptVersion,
            },
        };
    }
}
