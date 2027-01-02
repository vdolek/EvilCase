using System.Buffers;
using System.Text;

namespace EvilBrains.EvilCase.Business.Files.Text;

/// <summary>
/// Writes the text of a document as Markdown that shows it literally.
/// </summary>
internal static class MarkdownText
{
    // The longest name of an HTML entity with its semicolon.
    private const int MaxEntityLength = 32;

    private static readonly SearchValues<char> EntityCharacters = SearchValues.Create("0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz");

    /// <summary>
    /// A paragraph; a line break inside it stays one.
    /// </summary>
    public static string Paragraph(string text)
    {
        var lines = text
            .Split('\n')
            .Select(static line => EscapeLineStart(Inline(line.Trim())));

        return string.Join("\\\n", lines).Trim();
    }

    /// <summary>
    /// A text in one line after other ones, where no line start can have a meaning.
    /// </summary>
    public static string Line(string text)
    {
        return Inline(SingleLine(text));
    }

    public static string Heading(int level, string text)
    {
        var line = Inline(SingleLine(text));

        return line.Length == 0 ? "" : $"{new string('#', Math.Clamp(level, 1, 6))} {line}";
    }

    /// <summary>
    /// The first row is the header. Blank rows and blank columns at the end are left out; a table of nothing is empty.
    /// </summary>
    public static string Table(IEnumerable<IReadOnlyList<string>> rows)
    {
        var filled = rows
            .Where(static row => row.Any(static cell => !string.IsNullOrWhiteSpace(cell)))
            .ToList();

        if (filled.Count == 0)
            return "";

        var columnCount = filled.Max(static row => row.Count - row.Reverse().TakeWhile(string.IsNullOrWhiteSpace).Count());
        var table = new StringBuilder();

        foreach (var (index, row) in filled.Index())
        {
            // Only the header has to be as wide as the table; Markdown fills a shorter row itself.
            for (var column = 0; column < (index == 0 ? columnCount : Math.Min(row.Count, columnCount)); column++)
                table.Append("| ").Append(column < row.Count ? Cell(row[column]) : "").Append(' ');

            table.Append("|\n");

            if (index == 0)
                table.Insert(table.Length, "| --- ", columnCount).Append("|\n");
        }

        return table.ToString().TrimEnd('\n');
    }

    private static string Cell(string text)
    {
        return Inline(SingleLine(text)).Replace("|", "\\|", StringComparison.Ordinal);
    }

    private static string SingleLine(string text)
    {
        return string.Join(' ', text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
    }

    // The characters that open an emphasis, a code, a link, a strikethrough, HTML or an entity anywhere in a line.
    private static string Inline(string line)
    {
        var builder = new StringBuilder(line.Length);

        for (var index = 0; index < line.Length; index++)
        {
            var character = line[index];

            var isMarkup = character switch
            {
                '\\' or '`' or '*' or '[' or '<' or '~' => true,
                '_' => !IsInsideWord(line, index),
                '&' => IsEntity(line.AsSpan(index + 1)),
                _ => false,
            };

            if (isMarkup)
                builder.Append('\\');

            builder.Append(character);
        }

        return builder.ToString();
    }

    private static bool IsEntity(ReadOnlySpan<char> afterAmpersand)
    {
        var end = afterAmpersand[..Math.Min(afterAmpersand.Length, MaxEntityLength)].IndexOf(';');

        return end > 0 && afterAmpersand[..end].TrimStart('#').IndexOfAnyExcept(EntityCharacters) < 0;
    }

    private static bool IsInsideWord(string line, int index)
    {
        return index > 0 && index + 1 < line.Length && char.IsLetterOrDigit(line[index - 1]) && char.IsLetterOrDigit(line[index + 1]);
    }

    // A heading, a quote, a list item, a rule or an underline of a heading.
    private static string EscapeLineStart(string line)
    {
        if (line.Length == 0)
            return line;

        var digits = line.AsSpan().IndexOfAnyExceptInRange('0', '9');

        if (digits is > 0 and < 10 && line[digits] is '.' or ')' && IsBlankAt(line, digits + 1))
            return line.Insert(digits, "\\");

        var opens = line[0] switch
        {
            '#' or '>' => true,
            '=' => line.AsSpan().Trim('=').IsEmpty,
            '-' or '+' => IsBlankAt(line, 1) || line[1] == line[0],
            _ => false,
        };

        return opens ? "\\" + line : line;
    }

    private static bool IsBlankAt(string line, int index)
    {
        return index >= line.Length || char.IsWhiteSpace(line[index]);
    }
}
