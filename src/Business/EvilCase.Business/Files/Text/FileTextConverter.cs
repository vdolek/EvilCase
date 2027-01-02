using System.Diagnostics;
using System.Text;
using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.Domain.Files;
using EvilBrains.EvilCase.Formats;
using UglyToad.PdfPig;

namespace EvilBrains.EvilCase.Business.Files.Text;

/// <summary>
/// Makes the text of a file without a model: the content of a text file, a document written as Markdown.
/// </summary>
internal static class FileTextConverter
{
    /// <summary>
    /// The largest content of the format that is read; a PDF is held by its pages, not its size.
    /// </summary>
    public static long MaxBytes(FileTextFormat format)
    {
        return format switch
        {
            FileTextFormat.Pdf => FileLimits.MaxUploadBytes,
            FileTextFormat.DataMessage => FileLimits.MaxDataMessageBytes,
            FileTextFormat.None or FileTextFormat.PlainText or FileTextFormat.Word or FileTextFormat.Workbook or FileTextFormat.Image => FileLimits.MaxReadBytes,
            FileTextFormat.Email or FileTextFormat.Archive or FileTextFormat.SignedFile => FileLimits.MaxReadBytes,
            _ => throw new UnreachableException(),
        };
    }

    /// <summary>
    /// Throws where the content does not parse as its format says. A container goes through <see cref="FileContainer"/>.
    /// </summary>
    public static FileTextOutcome Convert(FileTextFormat format, byte[] content)
    {
        return format switch
        {
            FileTextFormat.None => new FileTextOutcome { State = FileTextState.NoText },
            FileTextFormat.PlainText => OfText(PlainText(content)),
            FileTextFormat.Word => OfText(WordText(content)),
            FileTextFormat.Workbook => WorkbookText(content),
            FileTextFormat.Pdf => new FileTextOutcome { State = FileTextState.NotTranscribed, Reason = FileTextReason.WithoutModel, PageCount = PdfPageCount(content) },
            FileTextFormat.Image => new FileTextOutcome { State = FileTextState.NotTranscribed, Reason = FileTextReason.WithoutModel },
            FileTextFormat.DataMessage or FileTextFormat.Email or FileTextFormat.Archive or FileTextFormat.SignedFile => throw new UnreachableException(),
            _ => throw new UnreachableException(),
        };
    }

    private static FileTextOutcome OfText(string text)
    {
        return string.IsNullOrWhiteSpace(text)
            ? new FileTextOutcome { State = FileTextState.NoText }
            : FileTextOutcome.Done(FileTextForm.Normalize(text));
    }

    // UTF-8 unless a byte order mark says otherwise.
    private static string PlainText(byte[] content)
    {
        using var reader = new StreamReader(new MemoryStream(content, writable: false), Encoding.UTF8, detectEncodingFromByteOrderMarks: true);

        return reader.ReadToEnd();
    }

    private static string WordText(byte[] content)
    {
        using var stream = new MemoryStream(content, writable: false);

        return DocxMarkdown.Convert(stream);
    }

    private static FileTextOutcome WorkbookText(byte[] content)
    {
        if (ZipContent.InflatesPast(content, WorkbookMarkdown.MaxUnpackedBytes))
            return FileTextOutcome.Unreadable(FileTextReason.TooLarge);

        return WorkbookMarkdown.ConvertOrDefault(content) is { } text ? OfText(text) : FileTextOutcome.Unreadable(FileTextReason.Damaged);
    }

    private static int PdfPageCount(byte[] content)
    {
        using var document = PdfDocument.Open(content);

        return document.NumberOfPages;
    }
}
