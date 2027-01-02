using EvilBrains.EvilCase.Domain.Files;

namespace EvilBrains.EvilCase.Tests.Files.Text;

public class FileTextFormTests
{
    [TestCase("<!-- page 1 -->\na\n\n<!-- page 2 -->\nb", 2, null)]
    [TestCase("<!-- page 1 -->\r\na\r\n<!-- page 2 -->\r\nb", 2, null)]
    [TestCase("<!-- page 1 -->\na\n<!-- page 2 -->\nb", null, null)]
    [TestCase("<!-- page 1 -->\na", 2, FileTextFormFailure.PageMarkers)]
    [TestCase("<!-- page 1 -->\na\n<!-- page 2 -->", 1, FileTextFormFailure.PageMarkers)]
    [TestCase("<!-- page 2 -->\na\n<!-- page 1 -->", 2, FileTextFormFailure.PageMarkers)]
    [TestCase("<!-- page 1 -->\na\n<!-- page 1 -->", 2, FileTextFormFailure.PageMarkers)]
    [TestCase("<!-- page 01 -->\na", 1, FileTextFormFailure.PageMarkers)]
    [TestCase("a", null, FileTextFormFailure.PageMarkers)]
    [TestCase("a", 0, null)]
    [TestCase("a\n<!-- page 1 -->", 0, FileTextFormFailure.PageMarkers)]
    [TestCase("a\n\\<!-- page 1 -->\nviz <!-- page 2 -->", 0, null)]
    public void EveryPageOfAPdfIsMarkedOnceInOrderAndNothingElseIs(string text, int? pageCount, FileTextFormFailure? failure)
    {
        Assert.That(FileTextForm.Check(text, pageCount), Is.EqualTo(failure));
    }

    [TestCase("---\ntitle: a\n---\ntext", FileTextFormFailure.FrontMatter)]
    [TestCase("---\n---\ntext", FileTextFormFailure.FrontMatter)]
    [TestCase("---\ntext", null)]
    [TestCase("text\n---\na\n---", null)]
    public void ATranscriptOpensWithoutFrontMatter(string text, FileTextFormFailure? failure)
    {
        Assert.That(FileTextForm.Check(text, pageCount: 0), Is.EqualTo(failure));
    }

    // An attribute stores its text as UTF-8, which has no lone surrogate.
    private static readonly string[][] InvalidTexts = [["a\0b", "a\uFFFDb"], ["a\uD83Db", "a\uFFFDb"], ["a\uDCC4", "a\uFFFD"]];

    [TestCase("a\n<!-- page 1 -->\nb", "a\n\\<!-- page 1 -->\nb")]
    [TestCase("---\na: b\n---\ntext", "***\na: b\n---\ntext")]
    [TestCase("---\ntext", "---\ntext")]
    public void WhatOnAPageLooksLikeTheFormIsEscaped(string page, string escaped)
    {
        var text = FileTextForm.Escape(page);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(text, Is.EqualTo(escaped));
            Assert.That(FileTextForm.Check(text, pageCount: 0), Is.Null);
        }
    }

    [TestCase(1, "<!-- page 1 -->\n\nnová\n\n<!-- page 2 -->\nb\n\n<!-- page 3 -->\nc")]
    [TestCase(3, "<!-- page 1 -->\na\n\n<!-- page 2 -->\nb\n\n<!-- page 3 -->\n\nnová")]
    public void APageIsReplacedBetweenItsMarkerAndTheNextOne(int page, string replaced)
    {
        var text = FileTextForm.ReplacePage("<!-- page 1 -->\na\n\n<!-- page 2 -->\nb\n\n<!-- page 3 -->\nc", page, "nová");

        Assert.That(text, Is.EqualTo(replaced));
    }

    [TestCaseSource(nameof(InvalidTexts))]
    public void ACharacterTheDatabaseRefusesBreaksTheFormAndIsReplaced(string text, string normalized)
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(FileTextForm.Check(text, pageCount: 0), Is.EqualTo(FileTextFormFailure.InvalidCharacter));
            Assert.That(FileTextForm.Normalize(text), Is.EqualTo(normalized));
        }
    }

    [Test]
    public void ACharacterOfTwoUnitsIsOneCharacter()
    {
        Assert.That(FileTextForm.Length("a\U0001F4C4b"), Is.EqualTo(3));
    }
}
