namespace EvilBrains.EvilCase.Business.Files.Text;

/// <summary>
/// The formats that carry a text, by the extension of the file name.
/// </summary>
internal static class FileTextFormats
{
    private static readonly Dictionary<string, FileTextFormat> Formats = Extensions();

    /// <summary>
    /// The LIKE patterns of the file names whose format carries a text.
    /// </summary>
    public static readonly string[] Patterns = [.. Formats.Keys.Select(static extension => "%" + extension)];

    public static FileTextFormat Of(string fileName)
    {
        return Formats.GetValueOrDefault(Path.GetExtension(fileName));
    }

    private static Dictionary<string, FileTextFormat> Extensions()
    {
        (FileTextFormat Format, string[] Extensions)[] formats =
        [
            (FileTextFormat.PlainText, [".txt", ".text", ".csv", ".tsv", ".log", ".md", ".markdown", ".json", ".xml", ".isdoc", ".html", ".htm", ".yaml", ".yml"]),
            (FileTextFormat.Word, [".docx"]),
            (FileTextFormat.Workbook, [".xlsx", ".xls"]),
            (FileTextFormat.Pdf, [".pdf"]),
            (FileTextFormat.Image, [".jpg", ".jpeg", ".png", ".gif", ".webp", ".heic", ".heif", ".bmp", ".avif"]),
        ];

        return formats
            .SelectMany(static format => format.Extensions, static (format, extension) => (format.Format, Extension: extension))
            .ToDictionary(static pair => pair.Extension, static pair => pair.Format, StringComparer.OrdinalIgnoreCase);
    }
}
