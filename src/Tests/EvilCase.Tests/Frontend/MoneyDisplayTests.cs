using EvilBrains.EvilCase.App.Models;

namespace EvilBrains.EvilCase.Tests.Frontend;

public class MoneyDisplayTests
{
    [TestCase("0", "0,00")]
    [TestCase("0.0049", "< 0,01")]
    [TestCase("0.005", "0,01")]
    [TestCase("1234.5", "1\u00A0234,50")]
    public void AnAmountReadsInCents(string amount, string text)
    {
        Assert.That(MoneyDisplay.Text(decimal.Parse(amount, CultureInfo.InvariantCulture)), Is.EqualTo(text));
    }

    [TestCase("50", "50")]
    [TestCase("50,25", "50.25")]
    [TestCase("50.25", "50.25")]
    [TestCase("1\u00A0234,50", "1234.50")]
    [TestCase("-5", null)]
    [TestCase("1.234,50", null)]
    [TestCase("", null)]
    public void AnAmountIsReadAsItIsWritten(string text, string? amount)
    {
        Assert.That(MoneyDisplay.Parse(text), Is.EqualTo(amount is null ? (decimal?)null : decimal.Parse(amount, CultureInfo.InvariantCulture)));
    }
}
