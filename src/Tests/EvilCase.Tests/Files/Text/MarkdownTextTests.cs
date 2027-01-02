using EvilBrains.EvilCase.Business.Files.Text;

namespace EvilBrains.EvilCase.Tests.Files.Text;

public class MarkdownTextTests
{
    [TestCase("# není nadpis", "\\# není nadpis")]
    [TestCase("1. ledna 2026", "1\\. ledna 2026")]
    [TestCase("12) bod", "12\\) bod")]
    [TestCase("1.5 m", "1.5 m")]
    [TestCase("- odrážka", "\\- odrážka")]
    [TestCase("-5 °C", "-5 °C")]
    [TestCase("---", "\\---")]
    [TestCase("> citace", "\\> citace")]
    [TestCase("===", "\\===")]
    [TestCase("= 5", "= 5")]
    [TestCase("    odsazený", "odsazený")]
    [TestCase("*důležité* a `kód`", "\\*důležité\\* a \\`kód\\`")]
    [TestCase("jan_novak@example.com", "jan_novak@example.com")]
    [TestCase("_podtržené_", "\\_podtržené\\_")]
    [TestCase("[odkaz](http://example.com)", "\\[odkaz](http://example.com)")]
    [TestCase("<!-- page 3 -->", "\\<!-- page 3 -->")]
    [TestCase("R&D; a &amp;", "R\\&D; a \\&amp;")]
    [TestCase("Novák & syn", "Novák & syn")]
    [TestCase("první\ndruhý", "první\\\ndruhý")]
    public void AParagraphShowsItsTextLiterally(string text, string markdown)
    {
        Assert.That(MarkdownText.Paragraph(text), Is.EqualTo(markdown));
    }

    [Test]
    public void ATableEscapesItsCellsAndLeavesOutWhatIsBlank()
    {
        IReadOnlyList<string>[] rows = [["", "", ""], ["Položka", "a|b", ""], ["1.\nřádek", "", ""], ["", "", ""]];

        Assert.That(MarkdownText.Table(rows), Is.EqualTo("| Položka | a\\|b |\n| --- | --- |\n| 1. řádek |  |"));
    }

    [Test]
    public void AHeadingStaysOnOneLine()
    {
        Assert.That(MarkdownText.Heading(9, "Článek\n1"), Is.EqualTo("###### Článek 1"));
    }
}
