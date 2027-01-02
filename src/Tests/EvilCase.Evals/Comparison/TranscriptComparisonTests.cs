namespace EvilBrains.EvilCase.Evals.Comparison;

public class TranscriptComparisonTests
{
    [Test]
    public void TheMarksOfMarkdownAndTheNotesAreNoErrors()
    {
        const string original = "# Výzva\n\nUhraďte 1 500 Kč.\n\n| Datum | Částka |\n| --- | --- |\n| 3. 4. 2026 | 250,50 |\n\n[podpis]\n";
        const string transcript = "<!-- page 1 -->\n**Výzva**\n\nUhraďte 1 500 Kč\\.\n\n|Datum|Částka|\n|:--|--:|\n|3. 4. 2026|250,50|\n\n[razítko: Vzorov]";

        var comparison = TranscriptComparison.Of(original, transcript);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(comparison.CharacterErrors, Is.Zero);
            Assert.That(comparison.LostNumbers, Is.Empty);
            Assert.That(comparison.MissingWords + comparison.AddedWords, Is.Zero);
        }
    }

    [Test]
    public void AChangedNumberIsLost()
    {
        var comparison = TranscriptComparison.Of("Účet 19-1234567890/0100, částka 1 500 Kč, dne 1. 5. 2026.", "Účet 19-1234567809/0100, částka 1500 Kč, dne 1. 5. 2026.");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(comparison.LostNumbers, Is.EqualTo(["19-1234567890/0100"]));
            Assert.That(comparison.Numbers, Is.EqualTo(5));
            Assert.That(comparison.CharacterErrors, Is.EqualTo(3));
        }
    }

    [Test]
    public void ANumberTheOriginalRepeatsCountsEachTime()
    {
        Assert.That(TranscriptComparison.Of("48 730 Kč a znovu 48 730 Kč", "48 730 Kč").LostNumbers, Is.EqualTo(["48730"]));
    }

    [Test]
    public void NumbersOfNeighbouringCellsStayApart()
    {
        const string original = "| 1234567890 | 123 |\n| 456 | 12 345,00 |";

        var comparison = TranscriptComparison.Of(original, "| 1234567899 | 128 |\n| 456 | 12345,00 |");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(comparison.Numbers, Is.EqualTo(4));
            Assert.That(comparison.LostNumbers, Is.EqualTo(["1234567890", "123"]));
        }
    }

    [Test]
    public void AnAmountWithoutItsMinusIsLost()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(TranscriptComparison.Of("| -12 345,00 |", "| 12 345,00 |").LostNumbers, Is.EqualTo(["-12345,00"]));
            Assert.That(TranscriptComparison.Of("| -12 345,00 |", "| −12 345,00 |").LostNumbers, Is.Empty);
        }
    }

    [Test]
    public void OmittedAndAddedTextIsCountedInWords()
    {
        var comparison = TranscriptComparison.Of("jedna dvě tři čtyři", "jedna tři čtyři pět šest");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(comparison.MissingWords, Is.EqualTo(1));
            Assert.That(comparison.AddedWords, Is.EqualTo(2));
            Assert.That(comparison.MissingWordRate, Is.EqualTo(25));
        }
    }
}
