using System.Text;
using EvilBrains.EvilCase.Business.Files.Text;
using EvilBrains.EvilCase.Domain.Files;
using EvilBrains.EvilCase.Tests.Files.Signatures;
using EvilBrains.EvilCase.Tests.Formats;

namespace EvilBrains.EvilCase.Tests.Files.Text;

public class FileContainerTests
{
    private static readonly FilePartBudget Unlimited = new(FileContainer.MaxParts, FileContainer.MaxPartBytes);

    [Test]
    public void ADataMessageGivesItsEnvelopeAndItsAttachments()
    {
        var outcome = Unpack("zprava.zfo", SyntheticZfo.Message(("Příloha.pdf", [1, 2, 3]), ("Příloha.pdf", [4])));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(outcome.Wording?.Text, Does.Contain("- Věc: Rozhodnutí o přestupku\n- Odesílatel: Testovací úřad, "));
            Assert.That(outcome.Wording?.Text, Does.Contain("- Dodáno: 2. 3. 2026 9:15 +01:00\n- Doručeno: 3. 3. 2026 10:20 +01:00\n- Přílohy:\n  - Příloha.pdf\n  - Příloha.pdf"));
            Assert.That(outcome.Parts, Is.EqualTo([new FilePart(1, "Příloha.pdf", 3), new FilePart(2, "Příloha.pdf", 1)]), "files of one name differ by their number");
        }
    }

    [Test]
    public void AReceiptListsItsEvents()
    {
        var outcome = Unpack("dorucenka.zfo", SyntheticZfo.Receipt());

        Assert.That(outcome.Wording?.Text, Does.Contain("- Události:\n  - 2. 3. 2026 9:15 +01:00 Zpráva byla podána."));
    }

    [Test]
    public void AnEmailGivesItsHeadersAndBodyWithPicturesMarked()
    {
        var outcome = Unpack("zprava.eml", Encoding.UTF8.GetBytes(EmailWithPicture));

        const string text = """
            - Od: Jan Testovací \<jan@example.test>
            - Komu: eva@example.test
            - Datum: 2. 3. 2026 10:15 +01:00
            - Předmět: Nabídka
            - Přílohy:
              - cenik.txt

            Dobrý den,

            přehled: [obrázek]\
            S pozdravem
            """;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(outcome.Wording?.Text, Is.EqualTo(text));
            Assert.That(outcome.Parts, Is.EqualTo([new FilePart(2, "cenik.txt", 4)]), "a picture the body shows is no part; the numbers still count it");
        }
    }

    [Test]
    public void AnOutlookMessageGivesItsAttachments()
    {
        var content = SyntheticMsg.Message(
            "Nabídka", ("Jan Testovací", "jan@example.test"), [], body: null, "<p>Dobrý&nbsp;den</p><script>alert(1)</script><div>a</div><div>b</div>", new DateTime(2026, 3, 2, 9, 15, 0, DateTimeKind.Utc), [("cenik.txt", [1, 2])]);

        var outcome = Unpack("zprava.msg", content);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(outcome.Wording?.Text, Does.EndWith("Dobrý\u00A0den\n\na\\\nb"));
            Assert.That(outcome.Parts, Is.EqualTo([new FilePart(1, "cenik.txt", 2)]));
            Assert.That(FileContainer.ReadPartOrDefault("zprava.msg", content, "1"), Has.Property(nameof(FilePartContent.FileName)).EqualTo("cenik.txt").And.Property(nameof(FilePartContent.Content)).EqualTo((byte[])[1, 2]));
        }
    }

    [TestCase("smlouva.pdf.p7m", "smlouva.pdf")]
    [TestCase("smlouva.p7m", "smlouva.pdf")]
    public void ASignedFileIsNamedByItsSignatureOrItsContent(string fileName, string partName)
    {
        var outcome = Unpack(fileName, SignedFile.Sign("%PDF-1.7"u8.ToArray(), detached: false));

        Assert.That(outcome.Parts, Is.EqualTo([new FilePart(1, partName, 8)]));
    }

    [Test]
    public void ADetachedSignatureHasNoText()
    {
        Assert.That(Unpack("smlouva.p7m", SignedFile.Sign("%PDF-1.7"u8.ToArray(), detached: true)).State, Is.EqualTo(FileTextState.NoText));
    }

    [TestCase(2, 100)]
    [TestCase(10, 5)]
    public void WhatIsOverTheLimitsIsLeftOutAndSaidInTheText(int count, long sizeBytes)
    {
        var archive = SyntheticZip.Archive(("slozka/a.txt", [1, 2]), ("b.txt", [3, 4, 5]), ("c.txt", [6]));

        var outcome = Unpack("prilohy.zip", archive, new FilePartBudget(count, sizeBytes));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(outcome.Parts, Is.EqualTo([new FilePart(1, "slozka/a.txt", 2), new FilePart(2, "b.txt", 3)]));
            Assert.That(outcome.LeftOutParts, Is.EqualTo(1));
            Assert.That(outcome.Wording?.Text, Is.EqualTo("- slozka/a.txt\n- b.txt\n- c.txt\n\n[nerozbalených souborů: 1]"));
        }
    }

    [Test]
    public void AFileOverTheSizeLimitLeavesTheRoomToTheOthers()
    {
        var outcome = Unpack("prilohy.zip", SyntheticZip.Archive(("velky.log", new byte[50]), ("b.txt", [1])), new FilePartBudget(10, 5));

        Assert.That((outcome.Parts, outcome.LeftOutParts), Is.EqualTo(((FilePart[])[new FilePart(2, "b.txt", 1)], 1)));
    }

    [Test]
    public void AnHtmlBodyKeepsItsPreformattedLinesAndLosesOnlyItsPictures()
    {
        var html = $"<img src=\"data:image/png;base64,{new string('A', 3_000_000)}\"><pre>Položka A 100\nPoložka B 200</pre>";

        Assert.That(HtmlText.Of(html), Does.EndWith("Položka A 100\nPoložka B 200"));
    }

    [TestCase("prilohy.zip")]
    [TestCase("zprava.zfo")]
    [TestCase("zprava.msg")]
    [TestCase("podpis.p7m")]
    public void ContentThatIsNoContainerIsDamaged(string fileName)
    {
        var outcome = Unpack(fileName, [1, 2, 3]);

        Assert.That((outcome.State, outcome.Reason), Is.EqualTo((FileTextState.Unreadable, FileTextReason.Damaged)));
    }

    [Test]
    public void APartIsReadThroughTheFilesItIsNestedIn()
    {
        var archive = SyntheticZip.Archive(("slozka/", []), ("a.txt", [1]), ("slozka/b.txt", [2]));
        var message = SyntheticZfo.Message(("c.txt", [3]), ("prilohy.zip", archive));

        var part = FileContainer.ReadPartOrDefault("zprava.zfo", message, "2/2");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(part?.FileName, Is.EqualTo("b.txt"));
            Assert.That(part?.Content, Is.EqualTo((byte[])[2]));
            Assert.That(FileContainer.ReadPartOrDefault("zprava.zfo", message, "1/1"), Is.Null, "a text file carries no files");
            Assert.That(FileContainer.ReadPartOrDefault("zprava.zfo", message, "3"), Is.Null);
        }
    }

    private const string EmailWithPicture = """
        From: =?UTF-8?Q?Jan_Testovac=C3=AD?= <jan@example.test>
        To: eva@example.test
        Subject: =?UTF-8?Q?Nab=C3=ADdka?=
        Date: Mon, 2 Mar 2026 10:15:00 +0100
        MIME-Version: 1.0
        Content-Type: multipart/mixed; boundary="m"

        --m
        Content-Type: text/html; charset=utf-8

        <html><head><style>p { color: red }</style></head><body><p>Dobrý   den,</p><p>přehled: <img src="cid:logo"><br>S pozdravem</p></body></html>
        --m
        Content-Type: image/png
        Content-ID: <logo>
        Content-Disposition: inline
        Content-Transfer-Encoding: base64

        AQID
        --m
        Content-Type: text/plain
        Content-Disposition: attachment; filename="cenik.txt"

        abcd
        --m--
        """;

    private static FileTextOutcome Unpack(string fileName, byte[] content, FilePartBudget? budget = null)
    {
        return FileContainer.Unpack(FileTextFormats.Of(fileName), fileName, content, budget ?? Unlimited);
    }
}
