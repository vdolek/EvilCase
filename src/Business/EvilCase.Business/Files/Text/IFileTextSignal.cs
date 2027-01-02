namespace EvilBrains.EvilCase.Business.Files.Text;

/// <summary>
/// Wakes the worker in this process as soon as a text waits for it.
/// </summary>
internal interface IFileTextSignal
{
    public void Set();

    /// <summary>
    /// Returns once set, or after the interval.
    /// </summary>
    public Task Wait(FileTextWork work, TimeSpan interval, CancellationToken token);
}
