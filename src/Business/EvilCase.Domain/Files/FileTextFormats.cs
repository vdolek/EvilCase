namespace EvilBrains.EvilCase.Domain.Files;

/// <summary>
/// The formats that carry a text, by the extension of the file name.
/// </summary>
public static class FileTextFormats
{
    private static readonly Dictionary<string, FileTextFormat> Formats = ByExtension();

    /// <summary>
    /// The extensions of the formats that carry a text, each with its dot.
    /// </summary>
    public static IReadOnlyCollection<string> Extensions => Formats.Keys;

    public static FileTextFormat Of(string fileName)
    {
        return Formats.GetValueOrDefault(Path.GetExtension(fileName));
    }

    /// <summary>
    /// Whether the file carries other files, which get texts of their own.
    /// </summary>
    public static bool IsContainer(string fileName)
    {
        return IsContainer(Of(fileName));
    }

    public static bool IsContainer(FileTextFormat format)
    {
        return format is FileTextFormat.DataMessage or FileTextFormat.Email or FileTextFormat.Archive or FileTextFormat.SignedFile;
    }

    /// <summary>
    /// Whether only a model reads the file.
    /// </summary>
    public static bool IsForModel(string fileName)
    {
        return Of(fileName) is FileTextFormat.Pdf or FileTextFormat.Image;
    }

    private static Dictionary<string, FileTextFormat> ByExtension()
    {
        (FileTextFormat Format, string[] Extensions)[] formats =
        [
            (FileTextFormat.PlainText, [".txt", ".text", ".csv", ".tsv", ".log", ".md", ".markdown", ".json", ".xml", ".isdoc", ".html", ".htm", ".yaml", ".yml"]),
            (FileTextFormat.Word, [".docx"]),
            (FileTextFormat.Workbook, [".xlsx", ".xls"]),
            (FileTextFormat.Pdf, [".pdf"]),
            (FileTextFormat.DataMessage, [".zfo"]),
            (FileTextFormat.Email, [".eml", ".msg"]),
            (FileTextFormat.Archive, [".zip", ".asice", ".sce", ".asics", ".scs"]),
            (FileTextFormat.SignedFile, [".p7m"]),
            (FileTextFormat.Image, [".jpg", ".jpeg", ".png", ".gif", ".webp", ".heic", ".heif", ".bmp", ".avif"]),
        ];

        return formats
            .SelectMany(static format => format.Extensions, static (format, extension) => (format.Format, Extension: extension))
            .ToDictionary(static pair => pair.Extension, static pair => pair.Format, StringComparer.OrdinalIgnoreCase);
    }
}
