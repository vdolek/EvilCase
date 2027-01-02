using System.Diagnostics;
using Microsoft.Extensions.Options;

namespace EvilBrains.EvilCase.Business.Files.Text;

internal sealed class FileTextSignal(IOptions<FileTextSettings> settings) : IFileTextSignal, IDisposable
{
    private readonly SemaphoreSlim conversion = new(0);

    private readonly SemaphoreSlim transcription = new(0);

    private readonly SemaphoreSlim screening = new(0);

    public void Set()
    {
        // A release for each waiting run is enough; one too many in a race costs an empty look into the queue.
        ReleaseUpTo(this.conversion, 1);
        ReleaseUpTo(this.transcription, settings.Value.ConcurrentPages);
        ReleaseUpTo(this.screening, 1);
    }

    public async Task Wait(FileTextWork work, TimeSpan interval, CancellationToken token)
    {
        var semaphore = work switch
        {
            FileTextWork.Conversion => this.conversion,
            FileTextWork.Transcription => this.transcription,
            FileTextWork.Screening => this.screening,
            _ => throw new UnreachableException(),
        };

        await semaphore.WaitAsync(interval, token);
    }

    public void Dispose()
    {
        this.conversion.Dispose();
        this.transcription.Dispose();
        this.screening.Dispose();
    }

    private static void ReleaseUpTo(SemaphoreSlim semaphore, int count)
    {
        var missing = count - semaphore.CurrentCount;

        if (missing > 0)
            semaphore.Release(missing);
    }
}
