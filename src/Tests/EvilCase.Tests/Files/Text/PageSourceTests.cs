using System.Text;
using EvilBrains.EvilCase.Business.Files.Text;
using EvilBrains.EvilCase.Domain.Files;
using ImageMagick;
using Microsoft.Extensions.AI;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;

namespace EvilBrains.EvilCase.Tests.Files.Text;

/// <summary>
/// The pictures of the tests are white with a red mark in the upper left corner, which tells how they are turned.
/// </summary>
public class PageSourceTests
{
    [Test]
    public void APictureTheModelTakesGoesAsItIs()
    {
        var picture = Picture(600, 800);

        var page = Image(picture);

        Assert.That((page.MediaType, page.Data.ToArray()), Is.EqualTo(("image/jpeg", picture)));
    }

    [Test]
    public void ALargePictureIsScaledToWhatTheModelSees()
    {
        using var page = Open(Image(Picture(3000, 4000)));

        Assert.That((page.Width, page.Height), Is.EqualTo((1932u, 2576u)));
    }

    [Test]
    public void APhotoIsTurnedAsTheCameraSays()
    {
        using var page = Open(Image(Photo()));

        Assert.That((page.Width, page.Height, Corner(page)), Is.EqualTo((800u, 600u, "upper right")));
    }

    [TestCase("picture.heic")]
    [TestCase("picture.avif")]
    public async Task AFormatTheModelDoesNotTakeIsConverted(string fileName)
    {
        var page = Image(await File.ReadAllBytesAsync(Path.Combine(TestContext.CurrentContext.TestDirectory, "Files", "Text", "Samples", fileName)));

        using var picture = Open(page);

        Assert.That((page.MediaType, picture.Width, picture.Height, Corner(picture)), Is.EqualTo(("image/jpeg", 320u, 200u, "upper left")));
    }

    [TestCase("<svg xmlns='http://www.w3.org/2000/svg' width='10' height='10'/>")]
    [TestCase("push graphic-context")]
    [TestCase("BM")]
    [TestCase("")]
    public void ContentThatIsNoKnownPictureIsRefused(string content)
    {
        Assert.That(() => Image(Encoding.UTF8.GetBytes(content)), Throws.Exception, "the library must not guess the format");
    }

    [TestCase(0, "upper left")]
    [TestCase(90, "upper right")]
    [TestCase(180, "lower right")]
    [TestCase(270, "lower left")]
    public void AScannedPageGoesAsItsPictureTurnedLikeThePage(int rotation, string corner)
    {
        var pdf = Pdf((page, _) =>
        {
            page.SetRotation(new PageRotationDegrees(rotation));
            page.AddJpeg(Picture(600, 800), new PdfRectangle(0, 0, 600, 800));
        });

        var content = Page(pdf);
        using var picture = Open(content);

        Assert.That((content.MediaType, Corner(picture)), Is.EqualTo(("image/jpeg", corner)));
    }

    [Test]
    public void APdfDoesNotTurnItsPictureAsTheCameraSays()
    {
        var pdf = Pdf(static (page, _) => page.AddJpeg(Photo(), new PdfRectangle(0, 0, 600, 800)));

        using var picture = Open(Page(pdf));

        Assert.That((picture.Width, picture.Height, Corner(picture), picture.Orientation), Is.EqualTo((600u, 800u, "upper left", Orientation.Undefined)));
    }

    [Test]
    public void LettersAScannerRecognizedDoNotMakeAScanATextPage()
    {
        var pdf = Pdf(static (page, font) =>
        {
            page.AddPng(DrawPng(), new PdfRectangle(0, 0, 600, 800));
            page.SetTextRenderingMode(TextRenderingMode.Neither);
            AddText(page, font, "recognized");
        });

        Assert.That(Page(pdf).MediaType, Is.EqualTo("image/png"));
    }

    [Test]
    public void AVisibleTextOverAScanKeepsThePageAPdf()
    {
        var pdf = Pdf(static (page, font) =>
        {
            page.AddPng(DrawPng(), new PdfRectangle(0, 0, 600, 800));
            AddText(page, font, "RECEIVED");
        });

        Assert.That(Page(pdf).MediaType, Is.EqualTo("application/pdf"), "the picture alone would leave the text out");
    }

    [Test]
    public void APictureOnPartOfAPageIsNoScan()
    {
        var pdf = Pdf(static (page, _) => page.AddPng(DrawPng(), new PdfRectangle(0, 0, 300, 400)));

        Assert.That(Page(pdf).MediaType, Is.EqualTo("application/pdf"));
    }

    [Test]
    public void ATextPageGoesAloneWithItsLetters()
    {
        var pdf = Pdf(static (page, font) => AddText(page, font, "first"), static (page, font) => AddText(page, font, "second"));

        using var pages = PageSource.Open(FileTextFormat.Pdf, pdf);
        using var sent = PdfDocument.Open(pages.Read(2).Data.ToArray());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(pages.Count, Is.EqualTo(2));
            Assert.That(sent.GetPages().Select(static page => page.Text), Is.EqualTo(["second"]));
        }
    }

    [TestCase("/V (123456)")]
    [TestCase("/Parent 5 0 R")]
    public void AFilledFieldOnlyAViewerDrawsIsNotLeftOut(string field)
    {
        Assert.That(() => Page(Form(field)), Throws.TypeOf<InvalidDataException>());
    }

    [TestCase("/V (123456) /F 2")]
    [TestCase("/V ()")]
    [TestCase("/V /Off")]
    public void AFieldWithNothingToShowStopsNoPage(string field)
    {
        Assert.That(Page(Form(field)).MediaType, Is.EqualTo("application/pdf"));
    }

    [Test]
    public void APageTakesNoPictureOfAnotherAlong()
    {
        var noise = new byte[11_000_000];
        new Random(1).NextBytes(noise);
        var picture = $"<< /Type /XObject /Subtype /Image /Width 11000 /Height 1000 /ColorSpace /DeviceGray /BitsPerComponent 8 /Length {noise.Length} >>\nstream\n{Encoding.Latin1.GetString(noise)}\nendstream";

        var pdf = RawPdf(
            "<< /Type /Catalog /Pages 2 0 R >>",
            "<< /Type /Pages /Kids [3 0 R 4 0 R] /Count 2 /MediaBox [0 0 600 800] /Resources 5 0 R >>",
            "<< /Type /Page /Parent 2 0 R /Contents 6 0 R /Resources 5 0 R >>",
            "<< /Type /Page /Parent 2 0 R /Contents 7 0 R /Resources 5 0 R >>",
            "<< /XObject << /First 8 0 R /Second 9 0 R >> >>",
            "<< /Length 32 >>\nstream\nq 99 0 0 99 0 0 cm /First Do Q  \nendstream",
            "<< /Length 32 >>\nstream\nq 99 0 0 99 0 0 cm /Second Do Q \nendstream",
            picture,
            picture);

        var page = Page(pdf);
        using var sent = PdfDocument.Open(page.Data.ToArray());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(page.Data.Length, Is.LessThan(12_000_000));
            Assert.That(sent.GetPage(1).GetImages().ToList(), Has.Count.EqualTo(1));
        }
    }

    private static byte[] Form(string field)
    {
        return RawPdf(
            "<< /Type /Catalog /Pages 2 0 R >>",
            "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 600 800] /Annots [4 0 R] >>",
            $"<< /Type /Annot /Subtype /Widget /Rect [10 10 200 30] {field} >>",
            "<< /FT /Tx /T (amount) /V (123456) >>");
    }

    /// <summary>
    /// The objects, from number 1, as a file.
    /// </summary>
    private static byte[] RawPdf(params IReadOnlyList<string> objects)
    {
        var pdf = new StringBuilder("%PDF-1.7\n");
        var table = new StringBuilder("0000000000 65535 f \n");

        foreach (var (index, content) in objects.Index())
        {
            table.Append(CultureInfo.InvariantCulture, $"{pdf.Length:D10} 00000 n \n");
            pdf.Append(CultureInfo.InvariantCulture, $"{index + 1} 0 obj\n{content}\nendobj\n");
        }

        var start = pdf.Length;
        pdf.Append(CultureInfo.InvariantCulture, $"xref\n0 {objects.Count + 1}\n{table}trailer\n<< /Size {objects.Count + 1} /Root 1 0 R >>\nstartxref\n{start}\n%%EOF");

        return Encoding.Latin1.GetBytes(pdf.ToString());
    }

    private static DataContent Image(byte[] content)
    {
        using var pages = PageSource.Open(FileTextFormat.Image, content);

        return pages.Read(1);
    }

    private static DataContent Page(byte[] pdf)
    {
        using var pages = PageSource.Open(FileTextFormat.Pdf, pdf);

        return pages.Read(1);
    }

    private static byte[] Pdf(params IReadOnlyList<Action<PdfPageBuilder, PdfDocumentBuilder.AddedFont>> pages)
    {
        using var document = new PdfDocumentBuilder();
        var font = document.AddStandard14Font(Standard14Font.Helvetica);

        foreach (var draw in pages)
            draw(document.AddPage(600, 800), font);

        return document.Build();
    }

    private static void AddText(PdfPageBuilder page, PdfDocumentBuilder.AddedFont font, string text)
    {
        page.AddText(text, 20, new PdfPoint(100, 400), font);
    }

    private static MagickImage Draw(uint width, uint height)
    {
        var picture = new MagickImage(MagickColors.White, width, height);
        using var mark = new MagickImage(MagickColors.Red, width / 5, height / 5);

        picture.Composite(mark, 0, 0);

        return picture;
    }

    private static byte[] Picture(uint width, uint height)
    {
        using var picture = Draw(width, height);

        return picture.ToByteArray(MagickFormat.Jpeg);
    }

    /// <summary>
    /// A picture whose camera asks for a quarter turn clockwise.
    /// </summary>
    private static byte[] Photo()
    {
        using var picture = Draw(600, 800);
        var exif = new ExifProfile();

        // The writer keeps the orientation only in a profile that holds one.
        exif.SetValue(ExifTag.Orientation, (ushort)6);
        picture.SetProfile(exif);
        picture.Orientation = Orientation.RightTop;

        return picture.ToByteArray(MagickFormat.Jpeg);
    }

    private static byte[] DrawPng()
    {
        using var picture = Draw(600, 800);

        return picture.ToByteArray(MagickFormat.Png);
    }

    private static MagickImage Open(DataContent page)
    {
        return new(page.Data.ToArray());
    }

    private static string Corner(MagickImage picture)
    {
        using var pixels = picture.GetPixels();

        (string Name, uint X, uint Y)[] corners =
        [
            ("upper left", 10, 10),
            ("upper right", picture.Width - 10, 10),
            ("lower left", 10, picture.Height - 10),
            ("lower right", picture.Width - 10, picture.Height - 10),
        ];

        return corners.Single(corner => pixels.GetPixel((int)corner.X, (int)corner.Y).ToColor()!.G < 100).Name;
    }
}
