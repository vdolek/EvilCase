using System.Text;
using System.Xml;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Vml;
using DocumentFormat.OpenXml.Wordprocessing;
using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.Domain.Files;

namespace EvilBrains.EvilCase.Business.Files.Text;

/// <summary>
/// The body of a Word document as Markdown: headings, paragraphs, lists, tables and text boxes in reading order, foot and
/// end notes after them. Headers and footers, hidden text and deleted text are left out.
/// </summary>
internal sealed class DocxMarkdown
{
    /// <summary>
    /// The most characters a part of the document may unpack to; a larger part is unreadable.
    /// </summary>
    public const long MaxPartCharacters = FileLimits.MaxReadBytes;

    /// <summary>
    /// The deepest nesting of a document that is read; the tree is walked by recursion.
    /// </summary>
    public const int MaxDepth = 256;

    // The most columns a table of Word has.
    private const int MaxColumns = 63;

    // Unicode noncharacters stand for what is Markdown while the text around it is escaped; a document has none.
    private const char ImageMark = '\uFDD0';

    private const char NoteStart = '\uFDD1';

    private const char NoteEnd = '\uFDD2';

    private readonly DocxNumbering numbering;

    private readonly Dictionary<string, Style> styles;

    private readonly Dictionary<long, Footnote> footnotes;

    private readonly Dictionary<long, Endnote> endnotes;

    private readonly StringBuilder markdown = new();

    private readonly List<(int Level, int Indent)> openItems = [];

    private readonly List<(string Label, OpenXmlElement Note)> notes = [];

    private readonly Dictionary<OpenXmlElement, string> noteLabels = [];

    private int footnoteCount;

    private int endnoteCount;

    private DocxMarkdown(MainDocumentPart part)
    {
        this.numbering = new DocxNumbering(part.NumberingDefinitionsPart);

        this.styles = (part.StyleDefinitionsPart?.Styles?.Elements<Style>() ?? [])
            .Where(static style => style.StyleId?.Value is not null)
            .DistinctBy(static style => style.StyleId!.Value!)
            .ToDictionary(static style => style.StyleId!.Value!, StringComparer.Ordinal);

        this.footnotes = (part.FootnotesPart?.Footnotes?.Elements<Footnote>() ?? [])
            .Where(static note => note.Id?.Value is not null)
            .ToDictionary(static note => note.Id!.Value);

        this.endnotes = (part.EndnotesPart?.Endnotes?.Elements<Endnote>() ?? [])
            .Where(static note => note.Id?.Value is not null)
            .ToDictionary(static note => note.Id!.Value);
    }

    /// <summary>
    /// Throws where the content is no Word document.
    /// </summary>
    public static string Convert(Stream content)
    {
        using var document = WordprocessingDocument.Open(content, isEditable: false, new OpenSettings { MaxCharactersInPart = MaxPartCharacters });

        if (document.MainDocumentPart is not { } part)
            return "";

        OpenXmlPart?[] read = [part, part.StyleDefinitionsPart, part.NumberingDefinitionsPart, part.FootnotesPart, part.EndnotesPart];

        foreach (var checkedPart in read.OfType<OpenXmlPart>())
            CheckDepth(checkedPart);

        if (part.Document?.Body is not { } body)
            return "";

        return new DocxMarkdown(part).Write(body);
    }

    // Loading a part recurses by its nesting too, so it is measured before.
    private static void CheckDepth(OpenXmlPart part)
    {
        using var stream = part.GetStream(FileMode.Open, FileAccess.Read);
        using var reader = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, MaxCharactersInDocument = MaxPartCharacters });

        while (reader.Read())
        {
            if (reader.Depth > MaxDepth)
                throw new XmlException("The document is nested too deep.");
        }
    }

    private string Write(Body body)
    {
        this.WriteBlocks(body);

        // A note can refer to another one, so the list grows while it is written.
        for (var index = 0; index < this.notes.Count; index++)
        {
            var (label, note) = this.notes[index];

            this.Append($"[^{label}]: {Finish(MarkdownText.Paragraph(this.FlatText(note)))}");
        }

        return this.markdown.ToString();
    }

    private void WriteBlocks(OpenXmlElement container)
    {
        foreach (var block in Blocks(container))
        {
            if (block is Table table)
                this.WriteTable(table);
            else
                this.WriteParagraph((Paragraph)block);
        }
    }

    // The paragraphs and tables of a container, through the wrappers Word puts around them.
    private static IEnumerable<OpenXmlElement> Blocks(OpenXmlElement container)
    {
        foreach (var child in container.ChildElements)
        {
            if (child is Paragraph or Table)
            {
                yield return child;
            }
            else if (child is SdtElement or SdtContentBlock or CustomXmlElement)
            {
                foreach (var inner in Blocks(child))
                    yield return inner;
            }
        }
    }

    private void WriteParagraph(Paragraph paragraph)
    {
        var boxes = new List<TextBoxContent>();
        var text = this.TextOf(paragraph, boxes);

        // Word numbers an empty paragraph too.
        var (label, level) = this.LabelOf(paragraph);

        if (!string.IsNullOrWhiteSpace(text) || (label.Length > 0 && !string.Equals(label, DocxNumbering.Bullet, StringComparison.Ordinal)))
        {
            if (this.HeadingLevel(paragraph) is { } heading)
                this.Append(Finish(MarkdownText.Heading(heading, WithLabel(label, text))));
            else if (ListMarker(label) is { } marker)
                this.AppendItem(level, marker, Finish(MarkdownText.Paragraph(text)));
            else
                this.Append(Finish(MarkdownText.Paragraph(WithLabel(label, text))));
        }

        foreach (var box in boxes)
            this.WriteBlocks(box);
    }

    private void WriteTable(Table table)
    {
        var rows = RowsOf(table)
            .Select(this.ColumnsOf)
            .ToList();

        this.Append(Finish(MarkdownText.Table(rows)));
    }

    private static IEnumerable<TableRow> RowsOf(OpenXmlElement container)
    {
        return container.ChildElements.SelectMany(static child => child switch
        {
            TableRow { TableRowProperties: { } properties } when properties.GetFirstChild<Deleted>() is not null => [],
            TableRow row => [row],
            SdtElement or SdtContentRow or CustomXmlElement => RowsOf(child),
            _ => [],
        });
    }

    // The text of a merged cell stands in the first of them.
    private List<string> ColumnsOf(TableRow row)
    {
        var columns = new List<string>();

        Skip(row.TableRowProperties?.GetFirstChild<GridBefore>()?.Val?.Value ?? 0);

        foreach (var (text, span) in this.CellsOf(row))
        {
            columns.Add(text);
            Skip(span - 1);
        }

        return columns;

        void Skip(int count)
        {
            for (var left = count; left > 0 && columns.Count < MaxColumns; left--)
                columns.Add("");
        }
    }

    private IEnumerable<(string Text, int Span)> CellsOf(OpenXmlElement container)
    {
        foreach (var child in container.ChildElements)
        {
            if (child is TableCell cell)
            {
                var properties = cell.TableCellProperties;
                var continues = properties?.VerticalMerge is { } merge && (merge.Val is null || merge.Val.Value == MergedCellValues.Continue);

                yield return (continues ? "" : this.FlatText(cell), properties?.GridSpan?.Val?.Value ?? 1);
            }
            else if (child is SdtElement or SdtContentCell or CustomXmlElement)
            {
                foreach (var inner in this.CellsOf(child))
                    yield return inner;
            }
        }
    }

    // The text of a table cell or a note, where no block can stand.
    private string FlatText(OpenXmlElement container)
    {
        var texts = new List<string>();

        foreach (var block in Blocks(container))
        {
            if (block is Paragraph paragraph)
            {
                var boxes = new List<TextBoxContent>();
                var text = this.TextOf(paragraph, boxes);

                texts.Add(WithLabel(this.LabelOf(paragraph).Label, text));
                texts.AddRange(boxes.Select(this.FlatText));
            }
            else
            {
                texts.AddRange(RowsOf(block).SelectMany(this.CellsOf).Select(static cell => cell.Text));
            }
        }

        return string.Join(' ', texts.Select(static text => text.Trim()).Where(static text => text.Length > 0));
    }

    private string TextOf(OpenXmlElement container, List<TextBoxContent> boxes)
    {
        var text = new StringBuilder();

        this.AppendText(container, text, boxes);

        return text.ToString();
    }

    private void AppendText(OpenXmlElement container, StringBuilder text, List<TextBoxContent> boxes)
    {
        foreach (var child in container.ChildElements)
        {
            if (LiteralOf(child) is { } literal)
                text.Append(literal);
            else if (child is FootnoteReference { Id.Value: var footnoteId })
                this.AppendNote(text, footnoteId, this.footnotes, prefix: "", ref this.footnoteCount);
            else if (child is EndnoteReference { Id.Value: var endnoteId })
                this.AppendNote(text, endnoteId, this.endnotes, prefix: "e", ref this.endnoteCount);
            else if (child is Drawing or Picture or EmbeddedObject)
                AppendDrawing(child, text, boxes);
            else if (child is AlternateContent)
                this.AppendText(child.GetFirstChild<AlternateContentChoice>() ?? child, text, boxes);
            else if (!this.IsLeftOut(child))
                this.AppendText(child, text, boxes);
        }
    }

    /// <summary>
    /// Null for an element that is no text itself.
    /// </summary>
    private static string? LiteralOf(OpenXmlElement element)
    {
        return element switch
        {
            DocumentFormat.OpenXml.Wordprocessing.Text or DocumentFormat.OpenXml.Math.Text => element.InnerText.Replace('\n', ' '),
            TabChar or PositionalTab => " ",
            CarriageReturn or Break { Type: null } => "\n",
            Break { Type: { } type } => type.Value == BreakValues.TextWrapping ? "\n" : " ",
            NoBreakHyphen => "-",
            SymbolChar symbol => SymbolText(symbol),
            _ => null,
        };
    }

    // Deleted and hidden text is not in the document as its reader sees it.
    private bool IsLeftOut(OpenXmlElement element)
    {
        return element is DeletedRun or MoveFromRun or ParagraphProperties || (element is Run run && this.IsHidden(run));
    }

    private bool IsHidden(Run run)
    {
        var vanish = run.RunProperties?.Vanish
            ?? this.StylesOf(run.RunProperties?.RunStyle?.Val?.Value)
                .Concat(this.StylesOf(run.Ancestors<Paragraph>().FirstOrDefault()))
                .Select(static style => style.StyleRunProperties?.Vanish)
                .FirstOrDefault(static own => own is not null);

        return vanish is not null && (vanish.Val?.Value ?? true);
    }

    private static void AppendDrawing(OpenXmlElement drawing, StringBuilder text, List<TextBoxContent> boxes)
    {
        var inner = drawing.Descendants<TextBoxContent>().ToList();

        if (inner.Count > 0)
            boxes.AddRange(inner.Where(static box => !box.Ancestors<TextBoxContent>().Any()).Where(static box => !box.Ancestors<AlternateContentFallback>().Any()));
        else if (drawing.Descendants<DocumentFormat.OpenXml.Drawing.Blip>().Any() || drawing.Descendants<ImageData>().Any())
            text.Append(ImageMark);
    }

    private void AppendNote<TNote>(StringBuilder text, long id, Dictionary<long, TNote> source, string prefix, ref int counter)
        where TNote : OpenXmlElement
    {
        if (!source.TryGetValue(id, out var note))
            return;

        if (!this.noteLabels.TryGetValue(note, out var label))
        {
            label = string.Create(CultureInfo.InvariantCulture, $"{prefix}{++counter}");

            this.noteLabels[note] = label;
            this.notes.Add((label, note));
        }

        text.Append(NoteStart).Append(label).Append(NoteEnd);
    }

    // A symbol font draws its own picture for a private code, which no other font shows.
    private static string SymbolText(SymbolChar symbol)
    {
        return int.TryParse(symbol.Char?.Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var code) && code is > 0x1F and < 0xD800
            ? ((char)code).ToString()
            : "[symbol]";
    }

    private int? HeadingLevel(Paragraph paragraph)
    {
        if (paragraph.ParagraphProperties?.OutlineLevel?.Val?.Value is { } own)
            return own < 9 ? own + 1 : null;

        foreach (var style in this.StylesOf(paragraph))
        {
            if (string.Equals(style.StyleName?.Val?.Value, "Title", StringComparison.OrdinalIgnoreCase))
                return 1;

            if (style.StyleParagraphProperties?.OutlineLevel?.Val?.Value is { } level)
                return level < 9 ? level + 1 : null;
        }

        return null;
    }

    private (string Label, int Level) LabelOf(Paragraph paragraph)
    {
        var own = paragraph.ParagraphProperties?.NumberingProperties;

        // A style can set the level alone and leave the numbering to the one it is based on.
        var inherited = this.StylesOf(paragraph)
            .Select(static style => style.StyleParagraphProperties?.NumberingProperties)
            .ToList();

        var numberId = own?.NumberingId?.Val?.Value ?? inherited.Select(static properties => properties?.NumberingId?.Val?.Value).FirstOrDefault(static id => id is not null);
        var level = own?.NumberingLevelReference?.Val?.Value
            ?? inherited.Select(static properties => properties?.NumberingLevelReference?.Val?.Value).FirstOrDefault(static index => index is not null)
            ?? 0;

        return (numberId is { } id ? this.numbering.NextLabel(id, level) : "", level);
    }

    // The style of the paragraph and what it is based on, nearest first.
    private IEnumerable<Style> StylesOf(Paragraph? paragraph)
    {
        return this.StylesOf(paragraph?.ParagraphProperties?.ParagraphStyleId?.Val?.Value);
    }

    private IEnumerable<Style> StylesOf(string? styleId)
    {
        for (var depth = 0; depth < 20 && styleId is not null && this.styles.TryGetValue(styleId, out var style); depth++)
        {
            yield return style;

            styleId = style.BasedOn?.Val?.Value;
        }
    }

    private static string WithLabel(string label, string text)
    {
        return label.Length == 0 ? text : $"{label} {text}";
    }

    // Markdown writes a bullet and a number; any other label stays a text.
    private static string? ListMarker(string label)
    {
        if (string.Equals(label, DocxNumbering.Bullet, StringComparison.Ordinal))
            return "-";

        return label is [.. var digits, '.' or ')'] && digits.Length is > 0 and < 10 && digits.All(char.IsAsciiDigit) ? label : null;
    }

    private void Append(string block)
    {
        if (block.Length == 0)
            return;

        if (this.markdown.Length > 0)
            this.markdown.Append("\n\n");

        this.markdown.Append(block);
        this.openItems.Clear();
    }

    private void AppendItem(int level, string marker, string text)
    {
        // Only another block closes the list, so an open item says the block before is one.
        if (this.markdown.Length > 0)
            this.markdown.Append(this.openItems.Count > 0 ? "\n" : "\n\n");

        while (this.openItems is [.., var last] && last.Level >= level)
            this.openItems.RemoveAt(this.openItems.Count - 1);

        var indent = this.openItems is [.., var parent] ? parent.Indent : 0;
        var inner = indent + marker.Length + 1;

        this.markdown
            .Append(' ', indent)
            .Append(marker)
            .Append(' ')
            .Append(text.Replace("\n", "\n" + new string(' ', inner), StringComparison.Ordinal));

        this.openItems.Add((level, inner));
    }

    private static string Finish(string text)
    {
        return text
            .Replace(ImageMark.ToString(), FileTextForm.Image, StringComparison.Ordinal)
            .Replace(NoteStart.ToString(), "[^", StringComparison.Ordinal)
            .Replace(NoteEnd.ToString(), "]", StringComparison.Ordinal);
    }
}
