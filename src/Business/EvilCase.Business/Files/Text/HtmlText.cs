using System.Text;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;

namespace EvilBrains.EvilCase.Business.Files.Text;

/// <summary>
/// The text of an HTML page in reading order, line by line. Nothing in the page runs or loads.
/// </summary>
internal static partial class HtmlText
{
    /// <summary>
    /// Stands for a picture; a Unicode noncharacter, so no text holds it.
    /// </summary>
    public const char PictureMark = '\uFDD0';

    // The parser slows down quadratically with nesting; no message a person wrote is longer.
    private const int MaxLength = 2_000_000;

    private static readonly HashSet<string> LeftOut = [with(StringComparer.Ordinal), "HEAD", "SCRIPT", "STYLE", "TEMPLATE", "TITLE", "NOSCRIPT"];

    private static readonly HashSet<string> Paragraphs = [with(StringComparer.Ordinal), "P", "H1", "H2", "H3", "H4", "H5", "H6", "BLOCKQUOTE", "PRE", "UL", "OL", "TABLE", "HR"];

    private static readonly HashSet<string> Lines = [with(StringComparer.Ordinal), "DIV", "TR", "LI", "SECTION", "ARTICLE", "HEADER", "FOOTER", "ADDRESS", "DT", "DD", "CENTER", "FORM"];

    // The pictures written inside the page are most of its length.
    [GeneratedRegex("""data:[^"'<>\s]{0,100};base64,[^"'<>\s]*""", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 5000)]
    private static partial Regex InlineData { get; }

    public static string Of(string html)
    {
        var page = InlineData.Replace(html, "");
        using var document = new HtmlParser().ParseDocument(page[..Math.Min(page.Length, MaxLength)]);

        var text = new StringBuilder();
        var preformatted = 0;

        // The nesting of a page has no limit, so the tree is walked without recursion.
        for (INode? node = document.Body; node is not null;)
        {
            var isLeftOut = LeftOut.Contains(node.NodeName);

            if (IsPreformatted(node))
                preformatted++;

            Open(node, text, preformatted > 0);

            if (!isLeftOut && node.FirstChild is { } child)
            {
                node = child;
                continue;
            }

            while (node is not null && node.NextSibling is null)
            {
                Close(node);
                node = node.Parent;
            }

            if (node is null)
                break;

            Close(node);
            node = node.NextSibling;
        }

        if (page.Length > MaxLength)
            text.Append("\n\n[text je zkrácený]");

        return text.ToString().Trim();

        void Close(INode closed)
        {
            if (IsPreformatted(closed))
                preformatted--;

            HtmlText.Close(closed, text);
        }
    }

    private static bool IsPreformatted(INode node)
    {
        return string.Equals(node.NodeName, "PRE", StringComparison.Ordinal);
    }

    private static void Open(INode node, StringBuilder text, bool isPreformatted)
    {
        if (isPreformatted && node is IText)
            text.Append(node.TextContent.ReplaceLineEndings("\n"));
        else if (node is IText { Data: var data })
            AppendText(data, text);
        else if (string.Equals(node.NodeName, "IMG", StringComparison.Ordinal))
            text.Append(PictureMark);
        else if (string.Equals(node.NodeName, "BR", StringComparison.Ordinal))
            text.Append('\n');
        else
            Break(node, text);
    }

    private static void Close(INode node, StringBuilder text)
    {
        if (node.NodeName is "TD" or "TH")
            AppendText(" ", text);
        else
            Break(node, text);
    }

    private static void Break(INode node, StringBuilder text)
    {
        if (text.Length == 0)
            return;

        var isParagraph = Paragraphs.Contains(node.NodeName);

        if ((isParagraph || Lines.Contains(node.NodeName)) && text[^1] != '\n')
            text.Append('\n');

        if (isParagraph && text is not [.., '\n', '\n'])
            text.Append('\n');
    }

    // White space collapses as the browser shows it.
    private static void AppendText(string data, StringBuilder text)
    {
        foreach (var character in data)
        {
            if (!char.IsWhiteSpace(character) || character == '\u00A0')
                text.Append(character);
            else if (text.Length > 0 && text[^1] is not (' ' or '\n'))
                text.Append(' ');
        }
    }
}
