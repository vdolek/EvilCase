namespace EvilBrains.EvilCase.Business.Files.Text;

/// <summary>
/// When work that waits for a model is tried again.
/// </summary>
internal static class ModelRetry
{
    /// <summary>
    /// How often a tenant at its cap looks whether a new period or a higher cap let it on.
    /// </summary>
    public static readonly TimeSpan CapDelay = TimeSpan.FromMinutes(5);

    /// <summary>
    /// For what only a change of the settings or of the provider's account mends.
    /// </summary>
    public static readonly TimeSpan StopDelay = TimeSpan.FromHours(1);

    /// <summary>
    /// 1, 4, 16 and 64 minutes: an outage of an hour costs no text.
    /// </summary>
    public static TimeSpan DelayAfter(int attempts)
    {
        return TimeSpan.FromMinutes(Math.Pow(4, attempts - 1));
    }
}
