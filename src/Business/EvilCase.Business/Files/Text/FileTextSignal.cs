namespace EvilBrains.EvilCase.Business.Files.Text;

internal sealed class FileTextSignal : IFileTextSignal, IDisposable
{
    private readonly SemaphoreSlim semaphore = new(0);

    public void Set()
    {
        // One waiting release is enough; a second one in a race costs an empty look into the queue.
        if (this.semaphore.CurrentCount == 0)
            this.semaphore.Release();
    }

    public async Task Wait(TimeSpan interval, CancellationToken token)
    {
        await this.semaphore.WaitAsync(interval, token);
    }

    public void Dispose()
    {
        this.semaphore.Dispose();
    }
}
