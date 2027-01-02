using ExcelDataReader;
using ExcelNumberFormat;

namespace EvilBrains.EvilCase.Formats;

/// <content>
/// The text of a workbook without its look.
/// </content>
public static partial class WorkbookReader
{
    /// <summary>
    /// The text of every shown sheet, no more than <paramref name="maxRows"/> rows of each and <paramref name="maxCharacters"/>
    /// of all, where an empty cell counts as one; <see langword="null"/> for content that is no workbook or cannot be read.
    /// </summary>
    public static IReadOnlyList<SheetText>? ReadTextOrDefault(byte[] content, int maxRows, int maxCharacters)
    {
        if (!ZipContent.IsZip(content) && !IsOle(content))
            return null;

        try
        {
            return ReadText(content, maxRows, maxCharacters);
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static List<SheetText> ReadText(byte[] content, int maxRows, int maxCharacters)
    {
        using var stream = new MemoryStream(content, writable: false);
        using var reader = ExcelReaderFactory.CreateReader(stream);

        var sheets = new List<SheetText>();
        var formats = new Dictionary<string, NumberFormat>(StringComparer.Ordinal);
        var left = (long)maxCharacters;

        do
        {
            if (!string.Equals(reader.VisibleState, "visible", StringComparison.Ordinal))
                continue;

            var columns = Enumerable.Range(0, Math.Min(reader.FieldCount, MaxColumns))
                .Where(column => ColumnWidth(reader.GetColumnWidth(column)) > 0)
                .ToList();
            var rows = new List<IReadOnlyList<string>>();
            var readRows = 0;

            while (readRows < maxRows && left > 0 && reader.Read())
            {
                readRows++;

                var row = columns.ConvertAll(column => CellText(reader, column, formats).Text);
                left -= row.Sum(static text => Math.Max(1L, text.Length));

                var filled = row.FindLastIndex(static text => !string.IsNullOrWhiteSpace(text)) + 1;
                row.RemoveRange(filled, row.Count - filled);

                // A hidden row has no height.
                if (row.Count > 0 && Pixels(reader.RowHeight) > 0)
                    rows.Add(row);
            }

            sheets.Add(new SheetText(reader.Name, rows, Math.Max(0, reader.RowCount - readRows)));
        }
        while (reader.NextResult());

        return sheets;
    }

    private static bool IsOle(byte[] content)
    {
        return content is [0xd0, 0xcf, 0x11, 0xe0, ..];
    }
}
