namespace EvilBrains.EvilCase.Domain.Time;

/// <summary>
/// The clocks the application's users live by.
/// </summary>
public static class PragueTime
{
    public static TimeZoneInfo Zone { get; } = TimeZoneInfo.FindSystemTimeZoneById("Europe/Prague");

    /// <summary>
    /// The UTC moment as it stood on Prague clocks.
    /// </summary>
    public static DateTimeOffset FromUtc(DateTime utc)
    {
        return TimeZoneInfo.ConvertTime(new DateTimeOffset(utc.Ticks, TimeSpan.Zero), Zone);
    }

    /// <summary>
    /// The UTC moment Prague clocks showed the time. A time the spring change skips is an hour later, a time the autumn
    /// change repeats is the later of the two.
    /// </summary>
    public static DateTime ToUtc(DateTime clock)
    {
        var time = DateTime.SpecifyKind(clock, DateTimeKind.Unspecified);

        return TimeZoneInfo.ConvertTimeToUtc(Zone.IsInvalidTime(time) ? time.AddHours(1) : time, Zone);
    }

    /// <summary>
    /// The UTC moment the month Prague clocks show began.
    /// </summary>
    public static DateTime MonthStart(DateTime utc)
    {
        var clock = FromUtc(utc);

        return ToUtc(new DateTime(clock.Year, clock.Month, 1));
    }
}
