using System.Text;

namespace EvilBrains.EvilCase.Domain.Files;

/// <summary>
/// The form of a transcript, the same for every way one is made: Markdown without front matter, each page of a PDF opened
/// by its marker on a line of its own.
/// </summary>
public static class FileTextForm
{
    /// <summary>
    /// What no check can tell, for whoever writes a transcript: a model as its prompt, an agent as the description of a tool.
    /// </summary>
    public const string Rules =
        "Literal and whole, in the language and the reading order of the original, nothing summarized, corrected or added. Headings, "
            + "lists and tables are Markdown without HTML; a heading the original does not have is not added; the text of a merged cell "
            + "stands in the first of its cells and the lines of one cell are joined by a space. An illegible "
            + $"place is {Illegible}; what is no text is described in brackets: [razítko: …], [podpis], [rukopis: …], [obrázek].";

    /// <summary>
    /// Stands for a place nobody can read.
    /// </summary>
    public const string Illegible = "[nečitelné]";

    /// <summary>
    /// Stands for a picture whose content is not read.
    /// </summary>
    public const string Image = "[obrázek]";

    /// <summary>
    /// Stands on a line of its own for a page whose transcription failed.
    /// </summary>
    public const string FailedPage = "[stranu se nepodařilo přepsat]";

    public static string PageMarker(int page)
    {
        return string.Create(CultureInfo.InvariantCulture, $"<!-- page {page} -->");
    }

    /// <summary>
    /// What breaks the form, or null. A <paramref name="pageCount"/> of 0 is a format without pages and allows no marker; null
    /// is a PDF whose pages were not counted.
    /// </summary>
    public static FileTextFormFailure? Check(string text, int? pageCount)
    {
        if (text.Contains('\0', StringComparison.Ordinal) || HasLoneSurrogate(text))
            return FileTextFormFailure.InvalidCharacter;

        if (HasFrontMatter(text))
            return FileTextFormFailure.FrontMatter;

        return HasPageMarkers(text, pageCount) ? null : FileTextFormFailure.PageMarkers;
    }

    /// <summary>
    /// The text with U+FFFD in place of each character the form refuses.
    /// </summary>
    public static string Normalize(string text)
    {
        var valid = text.Replace('\0', '\uFFFD');

        // An encoder writes U+FFFD for a lone surrogate.
        return HasLoneSurrogate(valid) ? Encoding.UTF8.GetString(Encoding.UTF8.GetBytes(valid)) : valid;
    }

    /// <summary>
    /// The transcript of a PDF from those of its pages.
    /// </summary>
    public static string OfPages(IEnumerable<string> pages)
    {
        return string.Join("\n\n", pages.Select(static (text, index) => Section(index + 1, text)));
    }

    /// <summary>
    /// The transcript with another text of the page; the other pages stay as they are. The transcript has the page.
    /// </summary>
    public static string ReplacePage(string transcript, int page, string text)
    {
        var lines = transcript.Split('\n');
        var start = Array.FindIndex(lines, line => string.Equals(line.TrimEnd('\r'), PageMarker(page), StringComparison.Ordinal));
        var end = Array.FindIndex(lines, start + 1, static line => IsPageMarker(line));

        string[] parts =
        [
            .. lines[..start],
            end < 0 ? Section(page, text) : Section(page, text) + "\n",
            .. end < 0 ? [] : lines[end..],
        ];

        return string.Join('\n', parts);
    }

    /// <summary>
    /// The text of a page with what only looks like a page marker or front matter written so that it reads the same and is none.
    /// </summary>
    public static string Escape(string text)
    {
        var escaped = string.Join('\n', text.Split('\n').Select(static line => IsPageMarker(line) ? "\\" + line : line));

        return HasFrontMatter(escaped) ? "***" + escaped["---".Length..] : escaped;
    }

    /// <summary>
    /// How many pages carry <see cref="FailedPage"/> instead of their text.
    /// </summary>
    public static int CountFailedPages(string transcript)
    {
        var count = 0;

        foreach (var line in transcript.AsSpan().EnumerateLines())
        {
            if (line is FailedPage)
                count++;
        }

        return count;
    }

    /// <summary>
    /// How many places carry <see cref="Illegible"/>.
    /// </summary>
    public static int CountIllegible(string transcript)
    {
        return transcript.AsSpan().Count(Illegible);
    }

    private static string Section(int page, string text)
    {
        return text.Length == 0 ? PageMarker(page) : $"{PageMarker(page)}\n\n{text}";
    }

    /// <summary>
    /// The length in Unicode characters, as the database counts them.
    /// </summary>
    public static int Length(string text)
    {
        return text.Length - text.Count(char.IsLowSurrogate);
    }

    private static bool HasLoneSurrogate(string text)
    {
        for (var index = 0; index < text.Length; index++)
        {
            if (!char.IsSurrogate(text[index]))
                continue;

            if (index + 1 == text.Length || !char.IsSurrogatePair(text[index], text[index + 1]))
                return true;

            index++;
        }

        return false;
    }

    // As the Markdown view reads it: the first line is a fence and a later line closes it.
    private static bool HasFrontMatter(string text)
    {
        var content = text.AsSpan().TrimStart('\uFEFF');
        var isFirst = true;

        foreach (var range in content.Split('\n'))
        {
            var isFence = content[range].TrimEnd() is "---";

            if (isFirst && !isFence)
                return false;

            if (!isFirst && isFence)
                return true;

            isFirst = false;
        }

        return false;
    }

    private static bool HasPageMarkers(ReadOnlySpan<char> text, int? pageCount)
    {
        var page = 0;

        foreach (var range in text.Split('\n'))
        {
            if (!IsPageMarker(text[range]))
                continue;

            page++;

            if (!text[range].TrimEnd('\r').SequenceEqual(PageMarker(page)))
                return false;
        }

        return pageCount is { } count ? page == count : page > 0;
    }

    private static bool IsPageMarker(ReadOnlySpan<char> line)
    {
        const string start = "<!-- page ";
        const string end = " -->";

        var content = line.TrimEnd('\r');

        return content.Length > start.Length + end.Length
            && content.StartsWith(start, StringComparison.Ordinal)
            && content.EndsWith(end, StringComparison.Ordinal)
            && !content[start.Length..^end.Length].ContainsAnyExceptInRange('0', '9');
    }
}
