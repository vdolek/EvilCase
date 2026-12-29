using EvilBrains.EvilCase.Domain.Time;

namespace EvilBrains.EvilCase.Domain.Ai;

/// <summary>
/// One month of spend, <see cref="From"/> inclusive and <see cref="To"/> exclusive, both UTC.
/// </summary>
public sealed record AiSpendPeriod
{
    public required DateTime From { get; init; }

    public required DateTime To { get; init; }

    /// <summary>
    /// The period the moment falls into. The periods follow one another monthly from the start, and before it too, at
    /// the same day and time by Prague clocks; a month without the day takes its last one.
    /// </summary>
    public static AiSpendPeriod Containing(DateTime start, DateTime moment)
    {
        var anchor = PragueTime.FromUtc(start).DateTime;
        var clock = PragueTime.FromUtc(moment);

        // Off by one at most: the month matches, the day or the time may not have come yet.
        var months = ((clock.Year - anchor.Year) * 12) + clock.Month - anchor.Month;

        if (Start(anchor, months) > moment)
            months--;

        return new() { From = Start(anchor, months), To = Start(anchor, months + 1) };
    }

    // Counted from the first start every time, so the 31st comes back after a shorter month.
    private static DateTime Start(DateTime anchor, int months)
    {
        return PragueTime.ToUtc(anchor.AddMonths(months));
    }
}
