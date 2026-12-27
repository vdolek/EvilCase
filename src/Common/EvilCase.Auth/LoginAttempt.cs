namespace EvilBrains.EvilCase.Auth;

/// <summary>
/// A sign-in attempt the lockout counted as a failure in advance.
/// </summary>
internal sealed record LoginAttempt
{
    public required string EmailHash { get; init; }

    /// <summary>
    /// The client's partition, and the known device's where the browser presented one.
    /// </summary>
    public required string[] Partitions { get; init; }

    /// <summary>
    /// Whether the attempt counts towards the e-mail's ceiling: a known device's does not.
    /// </summary>
    public required bool EveryClient { get; init; }

    public required DateTime Time { get; init; }
}
