using EvilBrains.EvilCase.Business.Tracing;
using EvilBrains.EvilCase.Domain.Users;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EvilBrains.EvilCase.Business.Files.Text;

/// <summary>
/// Makes the waiting texts, in the tenant and as the user of each: one after another where code reads the file, several at
/// once where a model does. Beside that it has the texts made checked, one after another. It looks into the queues as soon as
/// an upload or a new text wakes it and every 30 seconds, which takes up what a restart or a failed attempt left there.
/// </summary>
internal sealed class FileTextWorker(IFileTextSignal signal, IServiceScopeFactory scopeFactory, IOptions<FileTextSettings> settings, ILogger<FileTextWorker> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(30);

    /// <summary>
    /// False where no text waits.
    /// </summary>
    internal async Task<bool> ProcessNext(FileTextWork work, CancellationToken token)
    {
        await using var scope = scopeFactory.CreateAsyncScope();

        return work == FileTextWork.Screening
            ? await ScreenNext(scope.ServiceProvider, token)
            : await MakeNext(scope.ServiceProvider, work, token);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var transcriptions = Enumerable
            .Range(0, settings.Value.ConcurrentPages)
            .Select(async _ => await this.Work(FileTextWork.Transcription, stoppingToken));

        await Task.WhenAll([this.Work(FileTextWork.Conversion, stoppingToken), this.Work(FileTextWork.Screening, stoppingToken), .. transcriptions]);
    }

    private static async Task<bool> MakeNext(IServiceProvider services, FileTextWork work, CancellationToken token)
    {
        if (await services.GetRequiredService<IFileTextQueue>().TakeNextFileText(work, token) is not { } text)
            return false;

        using var span = Spans.Source.StartActivity("Make file text");
        span?.SetTag("evilcase.FileTextId", text.Id);
        span?.SetTag("evilcase.Attempt", text.Attempts);

        using var entered = services.GetRequiredService<IUserContext>().Enter(text.TenantId, text.UserId);

        if (work == FileTextWork.Transcription)
            await services.GetRequiredService<IFileTranscriber>().TranscribePages(text, token);
        else
            await services.GetRequiredService<IFileTextProcessor>().ProcessFileText(text, token);

        return true;
    }

    private static async Task<bool> ScreenNext(IServiceProvider services, CancellationToken token)
    {
        if (await services.GetRequiredService<IFileTextQueue>().TakeNextScreening(token) is not { } wording)
            return false;

        using var span = Spans.Source.StartActivity("Screen file text");
        span?.SetTag("evilcase.FileTextVersionId", wording.Id);
        span?.SetTag("evilcase.Attempt", wording.ScreeningAttempts);

        using var entered = services.GetRequiredService<IUserContext>().Enter(wording.TenantId, wording.UserId);

        await services.GetRequiredService<IFileTextScreener>().ScreenText(wording, token);

        return true;
    }

    private async Task Work(FileTextWork work, CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await signal.Wait(work, Interval, stoppingToken);

            try
            {
                while (await this.ProcessNext(work, stoppingToken))
                {
                    // The next one.
                }
            }
            catch (Exception exception) when (exception is not OperationCanceledException || !stoppingToken.IsCancellationRequested)
            {
                // The database is out of reach; the texts wait for the next look into the queue.
                logger.LogWarning(exception, "The queue of file texts was not read");
            }
        }
    }
}
