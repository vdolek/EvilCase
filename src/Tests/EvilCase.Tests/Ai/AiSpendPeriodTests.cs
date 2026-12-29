using EvilBrains.EvilCase.Domain.Ai;
using EvilBrains.EvilCase.Domain.Time;

namespace EvilBrains.EvilCase.Tests.Ai;

public class AiSpendPeriodTests
{
    [TestCase("2026-12-15T14:30", "2026-12-15T14:30", "2026-12-15T14:30", "2027-01-15T14:30", TestName = "ThePeriodStartsAtItsStart")]
    [TestCase("2026-12-15T14:30", "2027-01-15T14:29", "2026-12-15T14:30", "2027-01-15T14:30", TestName = "ThePeriodLastsToTheMinuteBeforeTheNext")]
    [TestCase("2026-12-15T14:30", "2027-01-15T14:30", "2027-01-15T14:30", "2027-02-15T14:30", TestName = "TheNextPeriodStartsAfterAMonth")]
    [TestCase("2026-12-15T14:30", "2028-03-01T00:00", "2028-02-15T14:30", "2028-03-15T14:30", TestName = "ThePeriodsRepeatForYears")]
    [TestCase("2026-12-15T14:30", "2026-12-15T14:29", "2026-11-15T14:30", "2026-12-15T14:30", TestName = "ThePeriodsReachBeforeTheStartToo")]
    [TestCase("2027-01-31T10:00", "2027-02-28T09:59", "2027-01-31T10:00", "2027-02-28T10:00", TestName = "AMonthWithoutTheDayTakesItsLastOne")]
    [TestCase("2027-01-31T10:00", "2027-03-01T00:00", "2027-02-28T10:00", "2027-03-31T10:00", TestName = "TheDayComesBackAfterAShorterMonth")]
    [TestCase("2027-01-31T10:00", "2028-02-29T12:00", "2028-02-29T10:00", "2028-03-31T10:00", TestName = "ALeapYearEndsFebruaryADayLater")]
    [TestCase("2027-03-15T14:30", "2027-04-15T14:29", "2027-03-15T14:30", "2027-04-15T14:30", TestName = "TheTimeStaysOverTheSpringChange")]
    [TestCase("2026-10-15T14:30", "2026-11-15T14:29", "2026-10-15T14:30", "2026-11-15T14:30", TestName = "TheTimeStaysOverTheAutumnChange")]
    [TestCase("2027-02-28T02:30", "2027-03-28T03:15", "2027-02-28T02:30", "2027-03-28T03:30", TestName = "ATimeTheSpringChangeSkipsStartsAnHourLater")]
    public void APeriodIsAMonthByPragueClocks(string start, string moment, string from, string to)
    {
        var period = AiSpendPeriod.Containing(Prague(start), Prague(moment));

        Assert.That(period, Is.EqualTo(new AiSpendPeriod { From = Prague(from), To = Prague(to) }));
    }

    [Test]
    public void ThePeriodsFollowWithoutAGapOrAnOverlap()
    {
        var start = Prague("2026-10-31T02:30");
        var period = AiSpendPeriod.Containing(start, start);

        for (var month = 0; month < 48; month++)
        {
            var next = AiSpendPeriod.Containing(start, period.To);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(next.From, Is.EqualTo(period.To));
                Assert.That(AiSpendPeriod.Containing(start, period.To.AddTicks(-1)), Is.EqualTo(period));
            }

            period = next;
        }
    }

    private static DateTime Prague(string clock)
    {
        return PragueTime.ToUtc(DateTime.Parse(clock, CultureInfo.InvariantCulture));
    }
}
