using EvilBrains.EvilCase.Api.Contract.Files;

namespace EvilBrains.EvilCase.Tests.Files;

public class FileNameRulesTests
{
    [Test]
    [TestCase("a.pdf", "b.PDF", true)]
    [TestCase("a.pdf", "a.docx", false)]
    [TestCase("a", "b", true)]
    [TestCase("a.pdf", "a", false)]
    [TestCase("Smlouva.pdf.p7s", "x.p7s", true)]
    public void ANewVersionKeepsTheExtensionIgnoringCase(string fileName, string otherFileName, bool expected)
    {
        Assert.That(FileNameRules.SameExtension(fileName, otherFileName), Is.EqualTo(expected));
    }

    [TestCase("Smlouva.pdf", "Smlouva.pdf")]
    [TestCase("slozka/Smlouva.pdf", "Smlouva.pdf")]
    [TestCase(@"C:\Users\Dokumenty\Smlouva.pdf", "Smlouva.pdf")]
    [TestCase(@"..\..\Smlouva.pdf", "Smlouva.pdf")]
    [TestCase(@"a/b\Smlouva.pdf", "Smlouva.pdf")]
    public void AnUploadedNameKeepsOnlyItsLastPathSegment(string fileName, string expected)
    {
        Assert.That(FileNameRules.LastSegment(fileName), Is.EqualTo(expected), "a Windows separator cuts the path as a slash does");
    }

    [TestCase("Z\u030Ca\u0301dost.pdf", "\u017D\u00E1dost.pdf")]
    [TestCase("slozka/Z\u030Ca\u0301dost.pdf", "\u017D\u00E1dost.pdf")]
    [TestCase("\u017D\u00E1dost.pdf", "\u017D\u00E1dost.pdf")]
    public void AStoredNameIsTheLastSegmentInNfc(string fileName, string expected)
    {
        Assert.That(FileNameRules.StoredName(fileName), Is.EqualTo(expected), "a name decomposed on macOS is stored as the same name composed");
    }
}
