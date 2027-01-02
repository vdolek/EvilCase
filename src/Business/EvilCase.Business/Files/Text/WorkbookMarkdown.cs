using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.Formats;

namespace EvilBrains.EvilCase.Business.Files.Text;

/// <summary>
/// The shown sheets of a workbook, each a table under a heading with its name.
/// </summary>
internal static class WorkbookMarkdown
{
    /// <summary>
    /// A sheet is read up to this row; the text says how many follow.
    /// </summary>
    internal const int MaxRows = 50_000;

    /// <summary>
    /// The most bytes the workbook may unpack to; a larger one is not read.
    /// </summary>
    public const long MaxUnpackedBytes = FileLimits.MaxUploadBytes;

    // A short file can repeat one long text in every cell.
    private const int MaxCharacters = (int)FileLimits.MaxReadBytes;

    /// <summary>
    /// Null for content that is no workbook or cannot be read.
    /// </summary>
    public static string? ConvertOrDefault(byte[] content)
    {
        if (WorkbookReader.ReadTextOrDefault(content, MaxRows, MaxCharacters) is not { } sheets)
            return null;

        var blocks = new List<string>();

        foreach (var sheet in sheets)
        {
            var table = MarkdownText.Table(sheet.Rows);

            if (table.Length == 0)
                continue;

            blocks.Add(MarkdownText.Heading(1, sheet.Name));
            blocks.Add(table);

            if (sheet.UnreadRows > 0)
                blocks.Add(string.Create(CultureInfo.InvariantCulture, $"[dalších řádků listu: {sheet.UnreadRows}]"));
        }

        return string.Join("\n\n", blocks);
    }
}
