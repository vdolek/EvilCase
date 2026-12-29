using EvilBrains.EvilCase.Domain.Time;

namespace EvilBrains.EvilCase.Tests.Time;

public class PragueTimeTests
{
    [TestCase("2026-01-15T14:30", "2026-01-15T13:30", TestName = "AWinterTimeIsAnHourAheadOfUtc")]
    [TestCase("2026-07-15T14:30", "2026-07-15T12:30", TestName = "ASummerTimeIsTwoHoursAheadOfUtc")]
    [TestCase("2027-03-28T02:30", "2027-03-28T01:30", TestName = "ATimeTheSpringChangeSkipsIsAnHourLater")]
    [TestCase("2026-10-25T02:30", "2026-10-25T01:30", TestName = "ATimeTheAutumnChangeRepeatsIsTheLaterOne")]
    public void AClockTimeBecomesItsMoment(string clock, string utc)
    {
        var moment = PragueTime.ToUtc(Parse(clock));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(moment, Is.EqualTo(Parse(utc)));
            Assert.That(moment.Kind, Is.EqualTo(DateTimeKind.Utc));
        }
    }

    [TestCase("2026-12-29T03:00", "2026-11-30T23:00", TestName = "AMonthStartsAtPragueMidnight")]
    [TestCase("2026-12-31T23:30", "2026-12-31T23:00", TestName = "TheMonthIsTheOnePragueClocksShow")]
    public void AMonthStartsByPragueClocks(string utc, string expected)
    {
        Assert.That(PragueTime.MonthStart(Parse(utc)), Is.EqualTo(Parse(expected)));
    }

    private static DateTime Parse(string text)
    {
        return DateTime.Parse(text, CultureInfo.InvariantCulture);
    }
}
