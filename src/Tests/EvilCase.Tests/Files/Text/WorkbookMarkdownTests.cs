using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using EvilBrains.EvilCase.Business.Files.Text;
using EvilBrains.EvilCase.Formats;

namespace EvilBrains.EvilCase.Tests.Files.Text;

public class WorkbookMarkdownTests
{
    [Test]
    public void EachSheetIsATableUnderItsName()
    {
        var content = Workbook(
            ("Přehled", [["Položka", "Částka"], ["Nájem", "12500"]], null),
            ("Prázdný", [], null),
            ("Poznámky", [["Sloučená", "", "c"]], "A1:B1"));

        const string expected =
            """
            # Přehled

            | Položka | Částka |
            | --- | --- |
            | Nájem | 12500 |

            # Poznámky

            | Sloučená |  | c |
            | --- | --- | --- |
            """;

        Assert.That(WorkbookMarkdown.ConvertOrDefault(content), Is.EqualTo(expected));
    }

    [Test]
    public void ALongSheetSaysHowManyRowsAreLeftOut()
    {
        var rows = Enumerable.Range(1, WorkbookMarkdown.MaxRows + 2)
            .Select(static row => new[] { row.ToString(CultureInfo.InvariantCulture) })
            .ToArray();

        Assert.That(WorkbookMarkdown.ConvertOrDefault(Workbook(("Dlouhý", rows, null))), Does.EndWith("[dalších řádků listu: 2]"));
    }

    [Test]
    public void ALongTextInEveryCellDoesNotGrowTheTextPastItsLimit()
    {
        var text = new string('a', 30_000);
        var rows = Enumerable.Range(0, 1_200).Select(_ => new[] { text }).ToArray();

        var markdown = WorkbookMarkdown.ConvertOrDefault(Workbook(("Dlouhý", rows, null)));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(markdown, Has.Length.LessThan(32_000_000));
            Assert.That(markdown, Does.EndWith("listu: 151]"), "the rows past the limit are counted, not read");
        }
    }

    [Test]
    public void AWorkbookThatUnpacksPastTheLimitIsNotRead()
    {
        var content = Workbook(("Dlouhý", [[new string('a', 1_000_000)]], null));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(ZipContent.InflatesPast(content, 1_000_000), Is.True);
            Assert.That(ZipContent.InflatesPast(content, 2_000_000), Is.False);
        }
    }

    private static byte[] Workbook(params (string Name, string[][] Rows, string? Merge)[] sheets)
    {
        using var content = new MemoryStream();

        using (var document = SpreadsheetDocument.Create(content, SpreadsheetDocumentType.Workbook))
        {
            var workbook = document.AddWorkbookPart();
            workbook.Workbook = new Workbook(new Sheets());

            foreach (var (index, (name, rows, merge)) in sheets.Index())
            {
                var part = workbook.AddNewPart<WorksheetPart>();
                part.Worksheet = new Worksheet(new SheetData(rows.Select(static row => new Row(row.Select(Cell)))));

                if (merge is not null)
                    part.Worksheet.Append(new MergeCells(new MergeCell { Reference = merge }));

                workbook.Workbook.Sheets!.Append(new Sheet { Id = workbook.GetIdOfPart(part), Name = name, SheetId = (uint)index + 1 });
            }
        }

        return content.ToArray();
    }

    private static Cell Cell(string text)
    {
        return new Cell(new InlineString(new DocumentFormat.OpenXml.Spreadsheet.Text(text))) { DataType = CellValues.InlineString };
    }
}
