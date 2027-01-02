using System.Text;
using System.Xml;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using EvilBrains.EvilCase.Business.Files.Text;

namespace EvilBrains.EvilCase.Tests.Files.Text;

public class DocxMarkdownTests
{
    private const string Namespaces =
        """
        xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main"
        xmlns:mc="http://schemas.openxmlformats.org/markup-compatibility/2006"
        xmlns:wps="http://schemas.microsoft.com/office/word/2010/wordprocessingShape"
        xmlns:v="urn:schemas-microsoft-com:vml"
        xmlns:a="http://schemas.openxmlformats.org/drawingml/2006/main"
        xmlns:wp="http://schemas.openxmlformats.org/drawingml/2006/wordprocessingDrawing"
        xmlns:pic="http://schemas.openxmlformats.org/drawingml/2006/picture"
        """;

    private const string Styles =
        """
        <w:style w:type="paragraph" w:styleId="Nzev"><w:name w:val="Title"/></w:style>
        <w:style w:type="paragraph" w:styleId="Nadpis2"><w:name w:val="heading 2"/><w:pPr><w:outlineLvl w:val="1"/></w:pPr></w:style>
        <w:style w:type="paragraph" w:styleId="Odstavec"><w:name w:val="Odstavec"/><w:basedOn w:val="Clanek"/><w:pPr><w:outlineLvl w:val="9"/><w:numPr><w:ilvl w:val="1"/></w:numPr></w:pPr></w:style>
        <w:style w:type="paragraph" w:styleId="Skryty"><w:name w:val="Skrytý"/><w:rPr><w:vanish/></w:rPr></w:style>
        <w:style w:type="character" w:styleId="SkrytyZnak"><w:name w:val="Skrytý znak"/><w:rPr><w:vanish/></w:rPr></w:style>
        <w:style w:type="paragraph" w:styleId="Clanek"><w:name w:val="Článek"/><w:basedOn w:val="Nadpis2"/><w:pPr><w:numPr><w:numId w:val="2"/></w:numPr></w:pPr></w:style>
        """;

    private const string Numbering =
        """
        <w:abstractNum w:abstractNumId="0">
          <w:lvl w:ilvl="0"><w:start w:val="1"/><w:numFmt w:val="decimal"/><w:lvlText w:val="%1."/></w:lvl>
          <w:lvl w:ilvl="1"><w:start w:val="1"/><w:numFmt w:val="lowerLetter"/><w:lvlText w:val="%2)"/></w:lvl>
          <w:lvl w:ilvl="2"><w:start w:val="1"/><w:numFmt w:val="bullet"/><w:lvlText w:val="-"/></w:lvl>
        </w:abstractNum>
        <w:abstractNum w:abstractNumId="1">
          <w:lvl w:ilvl="0"><w:start w:val="1"/><w:numFmt w:val="upperRoman"/><w:lvlText w:val="Čl. %1"/></w:lvl>
          <w:lvl w:ilvl="1"><w:start w:val="1"/><w:numFmt w:val="decimal"/><w:isLgl/><w:lvlText w:val="%1.%2"/></w:lvl>
        </w:abstractNum>
        <w:abstractNum w:abstractNumId="2">
          <w:styleLink w:val="Smlouva"/>
          <w:lvl w:ilvl="0"><w:start w:val="1"/><w:numFmt w:val="decimal"/><w:lvlText w:val="§ %1"/></w:lvl>
          <w:lvl w:ilvl="1"><w:start w:val="1"/><w:numFmt w:val="decimal"/><w:lvlRestart w:val="0"/><w:lvlText w:val="(%2)"/></w:lvl>
          <w:lvl w:ilvl="2"><w:start w:val="2000000000"/><w:numFmt w:val="lowerLetter"/><w:lvlText w:val="%3)"/></w:lvl>
        </w:abstractNum>
        <w:abstractNum w:abstractNumId="3"><w:numStyleLink w:val="Smlouva"/></w:abstractNum>
        <w:num w:numId="4"><w:abstractNumId w:val="3"/></w:num>
        <w:num w:numId="1"><w:abstractNumId w:val="0"/></w:num>
        <w:num w:numId="2"><w:abstractNumId w:val="1"/></w:num>
        <w:num w:numId="3"><w:abstractNumId w:val="0"/><w:lvlOverride w:ilvl="0"><w:startOverride w:val="5"/></w:lvlOverride></w:num>
        """;

    [Test]
    public void HeadingsFollowTheOutlineOfTheirStyle()
    {
        var markdown = Convert(Paragraph("Smlouva", "<w:pStyle w:val=\"Nzev\"/>") + Paragraph("Úvod", "<w:pStyle w:val=\"Nadpis2\"/>") + Paragraph("Text *smlouvy*."));

        Assert.That(markdown, Is.EqualTo("# Smlouva\n\n## Úvod\n\nText \\*smlouvy\\*."));
    }

    [Test]
    public void NumberedParagraphsCarryTheLabelsWordShows()
    {
        string[] paragraphs =
        [
            Paragraph("Předmět", "<w:pStyle w:val=\"Clanek\"/>"),
            Item("první", "1", "0"),
            Item("vnořený", "1", "1"),
            Item("odrážka", "1", "2"),
            Item("druhý", "1", "0"),
            Paragraph("Cena", "<w:pStyle w:val=\"Clanek\"/>"),
            Item("splatnost", "2", "1"),
            Item("od pěti", "3", "0"),
        ];

        var markdown = Convert(string.Concat(paragraphs));

        const string expected =
            """
            ## Čl. I Předmět

            1. první

            a) vnořený

            - odrážka
            2. druhý

            ## Čl. II Cena

            2.1 splatnost

            5. od pěti
            """;

        Assert.That(markdown, Is.EqualTo(expected));
    }

    [Test]
    public void AStyleThatSetsOnlyTheLevelTakesTheNumberingOfItsBase()
    {
        var markdown = Convert(
            Paragraph("Předmět", "<w:pStyle w:val=\"Clanek\"/>") + Paragraph("první", "<w:pStyle w:val=\"Odstavec\"/>") + Paragraph("druhý", "<w:pStyle w:val=\"Odstavec\"/>"));

        Assert.That(markdown, Is.EqualTo("## Čl. I Předmět\n\n1.1 první\n\n1.2 druhý"));
    }

    [Test]
    public void AListStyleNumbersAndALevelThatNeverRestartsRunsOn()
    {
        var markdown = Convert(Item("a", "4", "0") + Item("b", "4", "1") + Item("c", "4", "0") + Item("d", "4", "1"));

        Assert.That(markdown, Is.EqualTo("§ 1 a\n\n(1) b\n\n§ 2 c\n\n(2) d"));
    }

    [Test]
    public void AnItemStandsInsideTheItemAboveIt()
    {
        var markdown = Convert(Item("první", "1", "0") + Item("odrážka", "1", "2") + Item("druhý", "1", "0"));

        Assert.That(markdown, Is.EqualTo("1. první\n   - odrážka\n2. druhý"));
    }

    [Test]
    public void ATableKeepsTheTextOfAMergedCellInTheFirstOne()
    {
        string[] rows =
        [
            Cell("Strana", "<w:gridSpan w:val=\"2\"/>") + Cell("Podíl"),
            Cell("A", "<w:vMerge w:val=\"restart\"/>") + Cell("a1") + Cell("1/2"),
            Cell(text: "", "<w:vMerge/>") + Cell("a2") + Cell("1/2"),
        ];

        var markdown = Convert($"<w:tbl>{string.Concat(rows.Select(static row => $"<w:tr>{row}</w:tr>"))}</w:tbl>");

        Assert.That(markdown, Is.EqualTo("| Strana |  | Podíl |\n| --- | --- | --- |\n| A | a1 | 1/2 |\n|  | a2 | 1/2 |"));
    }

    [Test]
    public void ARowThatStartsFurtherRightKeepsItsColumns()
    {
        var total = $"<w:tr><w:trPr><w:gridBefore w:val=\"1\"/></w:trPr>{Cell("100")}{Cell("21")}</w:tr>";

        var markdown = Convert($"<w:tbl><w:tr>{Cell("Položka")}{Cell("Cena")}{Cell("DPH")}</w:tr>{total}</w:tbl>");

        Assert.That(markdown, Is.EqualTo("| Položka | Cena | DPH |\n| --- | --- | --- |\n|  | 100 | 21 |"));
    }

    [Test]
    public void NotesFollowTheText()
    {
        var markdown = Convert(
            "<w:p><w:r><w:t>Nárok</w:t></w:r><w:r><w:footnoteReference w:id=\"2\"/></w:r><w:r><w:t> trvá.</w:t></w:r><w:r><w:endnoteReference w:id=\"2\"/></w:r></w:p>",
            footnotes: "<w:footnote w:id=\"2\">" + Paragraph("Viz § 5.") + "</w:footnote>",
            endnotes: "<w:endnote w:id=\"2\">" + Paragraph("Závěr.") + "</w:endnote>");

        Assert.That(markdown, Is.EqualTo("Nárok[^1] trvá.[^e1]\n\n[^1]: Viz § 5.\n\n[^e1]: Závěr."));
    }

    [Test]
    public void ANoteThatRefersToItselfIsWrittenOnce()
    {
        var markdown = Convert(
            "<w:p><w:r><w:footnoteReference w:id=\"2\"/></w:r><w:r><w:footnoteReference w:id=\"2\"/></w:r></w:p>",
            footnotes: "<w:footnote w:id=\"2\"><w:p><w:r><w:t>Viz</w:t></w:r><w:r><w:footnoteReference w:id=\"2\"/></w:r></w:p></w:footnote>");

        Assert.That(markdown, Is.EqualTo("[^1][^1]\n\n[^1]: Viz[^1]"));
    }

    [Test]
    public void TextHiddenByAStyleIsLeftOut()
    {
        var markdown = Convert(
            Paragraph("Skryto", "<w:pStyle w:val=\"Skryty\"/>")
                + "<w:p><w:r><w:t>Vidět</w:t></w:r><w:r><w:rPr><w:rStyle w:val=\"SkrytyZnak\"/></w:rPr><w:t>skryto</w:t></w:r></w:p>"
                + "<w:p><w:pPr><w:pStyle w:val=\"Skryty\"/></w:pPr><w:r><w:rPr><w:vanish w:val=\"0\"/></w:rPr><w:t>Ukázáno</w:t></w:r></w:p>");

        Assert.That(markdown, Is.EqualTo("Vidět\n\nUkázáno"));
    }

    [Test]
    public void WhatTheReaderOfTheDocumentDoesNotSeeIsLeftOut()
    {
        var markdown = Convert(
            "<w:p><w:r><w:t>Platí</w:t></w:r><w:del><w:r><w:delText> neplatí</w:delText></w:r></w:del><w:ins><w:r><w:t> dál</w:t></w:r></w:ins>"
                + "<w:r><w:rPr><w:vanish/></w:rPr><w:t> skryté</w:t></w:r><w:r><w:instrText> PAGE </w:instrText></w:r></w:p>");

        Assert.That(markdown, Is.EqualTo("Platí dál"));
    }

    [Test]
    public void ATextBoxIsReadOnceAndAPictureIsNamed()
    {
        const string boxContent = "<w:txbxContent><w:p><w:r><w:t>V rámečku</w:t></w:r></w:p></w:txbxContent>";
        const string graphicOpen = "<w:drawing><wp:inline><a:graphic><a:graphicData uri=\"urn:example\">";
        const string graphicClose = "</a:graphicData></a:graphic></wp:inline></w:drawing>";

        var box = $"<mc:Choice Requires=\"wps\">{graphicOpen}<wps:wsp><wps:txbx>{boxContent}</wps:txbx></wps:wsp>{graphicClose}</mc:Choice>";
        var fallback = $"<mc:Fallback><w:pict><v:shape><v:textbox>{boxContent}</v:textbox></v:shape></w:pict></mc:Fallback>";
        var picture = $"{graphicOpen}<pic:pic><pic:blipFill><a:blip/></pic:blipFill></pic:pic>{graphicClose}";

        var markdown = Convert(
            $"<w:p><w:r><w:t>Vedle</w:t></w:r><w:r><mc:AlternateContent>{box}{fallback}</mc:AlternateContent></w:r></w:p><w:p><w:r><w:t xml:space=\"preserve\">Foto: </w:t></w:r><w:r>{picture}</w:r></w:p>");

        Assert.That(markdown, Is.EqualTo("Vedle\n\nV rámečku\n\nFoto: [obrázek]"));
    }

    [Test]
    public void AContentControlIsReadAsItsContent()
    {
        var markdown = Convert("<w:sdt><w:sdtContent>" + Paragraph("Vyplněno") + "</w:sdtContent></w:sdt><w:p><w:sdt><w:sdtContent><w:r><w:t>☒</w:t></w:r></w:sdtContent></w:sdt><w:r><w:tab/><w:t>Souhlasím</w:t></w:r></w:p>");

        Assert.That(markdown, Is.EqualTo("Vyplněno\n\n☒ Souhlasím"));
    }

    [Test]
    public void APartThatUnpacksPastTheLimitThrows()
    {
        var padding = new string(' ', (int)DocxMarkdown.MaxPartCharacters);

        Assert.That(() => Convert(padding), Throws.InstanceOf<XmlException>(), "a part past the limit is not unpacked, the file is unreadable");
    }

    [Test]
    public void ADocumentNestedTooDeepThrows()
    {
        const int depth = 100_000;
        var nested = new StringBuilder("<w:p>").Insert(5, "<w:ins>", depth).Insert(5 + (7 * depth), "</w:ins>", depth).Append("</w:p>");

        Assert.That(() => Convert(nested.ToString()), Throws.InstanceOf<XmlException>(), "recursion over the document would take the process down");
    }

    [Test]
    public void ANumberTheDocumentDeclaresDoesNotGrowTheText()
    {
        var markdown = Convert($"<w:tbl><w:tr>{Cell("a", "<w:gridSpan w:val=\"2000000000\"/>")}{Cell("b")}</w:tr></w:tbl>{Item("c", "4", "2")}");

        Assert.That(markdown, Has.Length.LessThan(1000));
    }

    private static string Paragraph(string text, string properties = "")
    {
        return $"<w:p><w:pPr>{properties}</w:pPr><w:r><w:t xml:space=\"preserve\">{text}</w:t></w:r></w:p>";
    }

    private static string Item(string text, string numberId, string level)
    {
        return Paragraph(text, $"<w:numPr><w:ilvl w:val=\"{level}\"/><w:numId w:val=\"{numberId}\"/></w:numPr>");
    }

    private static string Cell(string text, string properties = "")
    {
        return $"<w:tc><w:tcPr>{properties}</w:tcPr>{Paragraph(text)}</w:tc>";
    }

    private static string Convert(string body, string footnotes = "", string endnotes = "")
    {
        using var content = new MemoryStream();

        using (var document = WordprocessingDocument.Create(content, WordprocessingDocumentType.Document))
        {
            var main = document.AddMainDocumentPart();

            Feed(main, "document", $"<w:body>{body}</w:body>");
            Feed(main.AddNewPart<StyleDefinitionsPart>(), "styles", Styles);
            Feed(main.AddNewPart<NumberingDefinitionsPart>(), "numbering", Numbering);
            Feed(main.AddNewPart<FootnotesPart>(), "footnotes", footnotes);
            Feed(main.AddNewPart<EndnotesPart>(), "endnotes", endnotes);
        }

        content.Position = 0;

        return DocxMarkdown.Convert(content);
    }

    private static void Feed(OpenXmlPart part, string root, string inner)
    {
        using var xml = new MemoryStream(Encoding.UTF8.GetBytes($"<w:{root} {Namespaces}>{inner}</w:{root}>"));
        part.FeedData(xml);
    }
}
