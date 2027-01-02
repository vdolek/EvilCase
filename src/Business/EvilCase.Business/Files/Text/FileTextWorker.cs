using EvilBrains.EvilCase.Business.Tracing;
using EvilBrains.EvilCase.Domain.Users;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace EvilBrains.EvilCase.Business.Files.Text;

/// <summary>
/// Makes the waiting texts one after another, in the tenant and as the user of each. It looks into the queue as soon as an
/// upload wakes it and every 30 seconds, which takes up what a restart or a failed attempt left there.
/// </summary>
internal sealed class FileTextWorker(IFileTextSignal signal, IServiceScopeFactory scopeFactory, ILogger<FileTextWorker> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(30);

    /// <summary>
    /// False where no text waits.
    /// </summary>
    internal async Task<bool> ProcessNext(CancellationToken token)
    {
        await using var scope = scopeFactory.CreateAsyncScope();

        if (await scope.ServiceProvider.GetRequiredService<IFileTextQueue>().TakeNextFileText(token) is not { } text)
            return false;

        using var span = Spans.Source.StartActivity("Make file text");
        span?.SetTag("evilcase.FileTextId", text.Id);
        span?.SetTag("evilcase.Attempt", text.Attempts);

        using var entered = scope.ServiceProvider.GetRequiredService<IUserContext>().Enter(text.TenantId, text.UserId);

        await scope.ServiceProvider.GetRequiredService<IFileTextProcessor>().ProcessFileText(text, token);

        return true;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await signal.Wait(Interval, stoppingToken);

            try
            {
                while (await this.ProcessNext(stoppingToken))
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
