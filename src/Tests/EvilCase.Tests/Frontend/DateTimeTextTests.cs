using EvilBrains.EvilCase.App.Models;

namespace EvilBrains.EvilCase.Tests.Frontend;

public class DateTimeTextTests
{
    [TestCase("9. 12. 2026")]
    [TestCase("9.12.2026")]
    [TestCase(" 9 12 2026 ")]
    [TestCase("9/12/2026")]
    [TestCase("09-12-2026")]
    [TestCase("9.12.26")]
    [TestCase("9. 12. 2026.")]
    public void ADayIsReadInEveryCzechSpelling(string text)
    {
        Assert.That(DateText.TryParse(text, out var day) ? DateText.Format(day) : null, Is.EqualTo("9. 12. 2026"));
    }

    [TestCase("")]
    [TestCase("31. 2. 2026")]
    [TestCase("9. 13. 2026")]
    [TestCase("2026-12-09")]
    [TestCase("9122026")]
    [TestCase("9. 12.")]
    [TestCase("９ １２ ２０２６")]
    public void TextThatIsNoDayIsRefused(string text)
    {
        Assert.That(DateText.TryParse(text, out _), Is.False);
    }

    [TestCase("9:05", "9:05")]
    [TestCase("09:05", "9:05")]
    [TestCase("9.05", "9:05")]
    [TestCase("9 05", "9:05")]
    [TestCase("905", "9:05")]
    [TestCase("1430", "14:30")]
    [TestCase("9", "9:00")]
    [TestCase("23:59", "23:59")]
    public void ATimeIsReadInEveryCzechSpelling(string text, string expected)
    {
        Assert.That(TimeText.TryParse(text, out var time) ? TimeText.Format(time) : null, Is.EqualTo(expected));
    }

    [TestCase("")]
    [TestCase("24:00")]
    [TestCase("9:60")]
    [TestCase("9:5")]
    [TestCase("12345")]
    [TestCase("１４３０")]
    public void TextThatIsNoTimeIsRefused(string text)
    {
        Assert.That(TimeText.TryParse(text, out _), Is.False);
    }
}
