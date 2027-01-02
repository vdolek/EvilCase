namespace EvilBrains.EvilCase.Evals.Generator;

/// <summary>
/// Places the Markdown of a sample on an A4 page. It knows what the samples use: headings, paragraphs whose lines stay lines,
/// lists, tables, a signature and a stamp.
/// </summary>
internal sealed class PageLayout
{
    public const double Width = 595;

    public const double Height = 842;

    /// <summary>
    /// A sample that starts with this line is set in small print.
    /// </summary>
    public const string SmallPrint = "<!-- small -->";

    private const double Margin = 57;

    private const double CellPadding = 4;

    private readonly double size;

    private double top = Margin;

    private PageLayout(double size)
    {
        this.size = size;
    }

    public List<PageText> Texts { get; } = [];

    public List<PageLine> Lines { get; } = [];

    /// <summary>
    /// The top left corners of the signatures.
    /// </summary>
    public List<(double X, double Y)> Signatures { get; } = [];

    public List<PageStamp> Stamps { get; } = [];

    private double LineHeight => this.size * 1.3;

    public static PageLayout Of(string markdown)
    {
        var isSmall = markdown.StartsWith(SmallPrint, StringComparison.Ordinal);
        var layout = new PageLayout(isSmall ? 8 : 10.5);
        var lines = markdown.Split('\n').Skip(isSmall ? 1 : 0).ToList();

        for (var index = 0; index < lines.Count; index++)
        {
            if (!IsRow(lines[index]))
            {
                layout.Add(lines[index]);
                continue;
            }

            var table = lines.Skip(index).TakeWhile(IsRow).ToList();

            layout.AddTable(table);
            index += table.Count - 1;
        }

        return layout.top <= Height - Margin ? layout : throw new InvalidOperationException("The sample does not fit on a page.");
    }

    private void Add(string line)
    {
        if (line.Length == 0)
        {
            this.top += this.LineHeight * 0.5;
        }
        else if (string.Equals(line, "[podpis]", StringComparison.Ordinal))
        {
            this.Signatures.Add((Margin + (this.Signatures.Count * 180), this.top));
            this.top += this.LineHeight * 2;
        }
        else if (line.StartsWith("[razítko: ", StringComparison.Ordinal))
        {
            this.Stamps.Add(new(line["[razítko: ".Length..^1], Width - Margin - 70, this.top - 20, 48));
        }
        else if (line.StartsWith("# ", StringComparison.Ordinal))
        {
            this.AddLines(line[2..], this.size * 1.4, isBold: true);
        }
        else if (line.StartsWith("## ", StringComparison.Ordinal))
        {
            this.AddLines(line[3..], this.size * 1.1, isBold: true);
        }
        else if (line.StartsWith("- ", StringComparison.Ordinal))
        {
            this.Texts.Add(new("•", Margin + 6, this.top + this.size, this.size, IsBold: false));
            this.AddLines(line[2..], this.size, isBold: false, indent: 20);
        }
        else
        {
            this.AddLines(line, this.size, isBold: false);
        }
    }

    private void AddLines(string text, double textSize, bool isBold, double indent = 0)
    {
        foreach (var line in Wrap(text, textSize, isBold, Width - (2 * Margin) - indent))
        {
            this.Texts.Add(new(line, Margin + indent, this.top + textSize, textSize, isBold));
            this.top += textSize * 1.3;
        }
    }

    private void AddTable(IReadOnlyList<string> table)
    {
        var rows = table
            .Where(static line => !line.StartsWith("| ---", StringComparison.Ordinal))
            .Select(static line => line.Trim('|').Split('|', StringSplitOptions.TrimEntries))
            .ToList();

        // A table that goes on from the page before has no header here.
        var hasHeader = rows.Count < table.Count;
        var widths = ColumnWidths(rows, this.size);
        var start = this.top;

        this.Lines.Add(new(Margin, this.top, Margin + widths.Sum(), this.top));

        foreach (var (row, cells) in rows.Index())
        {
            var isBold = hasHeader && row == 0;
            var wrapped = cells.Select((cell, column) => Wrap(cell, this.size, isBold, widths[column] - (2 * CellPadding)).ToList()).ToList();

            foreach (var (column, lines) in wrapped.Index())
            {
                foreach (var (line, text) in lines.Index())
                    this.Texts.Add(new(text, Margin + widths.Take(column).Sum() + CellPadding, this.top + this.size + 2 + (line * this.LineHeight), this.size, isBold));
            }

            this.top += (wrapped.Max(static lines => lines.Count) * this.LineHeight) + CellPadding;
            this.Lines.Add(new(Margin, this.top, Margin + widths.Sum(), this.top));
        }

        for (var column = 0; column <= widths.Count; column++)
        {
            var x = Margin + widths.Take(column).Sum();

            this.Lines.Add(new(x, start, x, this.top));
        }
    }

    /// <summary>
    /// The width of the longest cell, narrowed in the widest column where the table would not fit.
    /// </summary>
    private static List<double> ColumnWidths(IReadOnlyList<string[]> rows, double size)
    {
        const double available = Width - (2 * Margin);

        var widths = Enumerable
            .Range(0, rows[0].Length)
            .Select(column => rows.Max(row => PageFonts.Width(row[column], size, isBold: true)) + (2 * CellPadding) + 2)
            .ToList();

        var widest = widths.IndexOf(widths.Max());

        widths[widest] -= Math.Max(0, widths.Sum() - available);

        return widths;
    }

    private static bool IsRow(string line)
    {
        return line is ['|', ..];
    }

    private static IEnumerable<string> Wrap(string text, double size, bool isBold, double width)
    {
        var line = "";

        foreach (var word in text.Split(' '))
        {
            var longer = line.Length == 0 ? word : $"{line} {word}";

            if (line.Length > 0 && PageFonts.Width(longer, size, isBold) > width)
            {
                yield return line;
                line = word;
            }
            else
            {
                line = longer;
            }
        }

        yield return line;
    }
}
