using System.Diagnostics;
using ImageMagick;
using ImageMagick.Drawing;
using Microsoft.Extensions.AI;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Writer;

namespace EvilBrains.EvilCase.Evals.Generator;

/// <summary>
/// Draws a sample as a user uploads it: a PDF with letters, or a picture that looks like a scan, a photo or a fax.
/// </summary>
internal static class PageRenderer
{
    private const double PixelsPerPoint = 150 / 72d;

    private static readonly MagickColor Ink = new("#141414");

    private static readonly MagickColor StampInk = new("#4a5a9a");

    public static DataContent Render(SamplePage page, SamplePageForm form)
    {
        var layout = PageLayout.Of(page.Markdown);

        if (form == SamplePageForm.TextPdf)
            return new(Pdf(layout), "application/pdf");

        using var image = Draw(layout);

        Degrade(image, form);

        if (form == SamplePageForm.ScannedPdf)
            return new(ScannedPdf(image), "application/pdf");

        // JPEG blurs the two colours of a fax.
        return form == SamplePageForm.Fax ? new(image.ToByteArray(MagickFormat.Png), "image/png") : new(image.ToByteArray(MagickFormat.Jpeg), "image/jpeg");
    }

    private static byte[] Pdf(PageLayout layout)
    {
        using var document = new PdfDocumentBuilder();

        var regular = document.AddTrueTypeFont(File.ReadAllBytes(PageFonts.Regular));
        var bold = document.AddTrueTypeFont(File.ReadAllBytes(PageFonts.Bold));
        var page = document.AddPage(PageSize.A4);

        foreach (var text in layout.Texts)
            page.AddText(text.Text, text.Size, new PdfPoint(text.X, PageLayout.Height - text.Baseline), text.IsBold ? bold : regular);

        foreach (var line in layout.Lines)
            page.DrawLine(new PdfPoint(line.FromX, PageLayout.Height - line.FromY), new PdfPoint(line.ToX, PageLayout.Height - line.ToY), 0.5);

        foreach (var (x, y) in layout.Signatures)
        {
            foreach (var (from, to) in Signature(x, y).Zip(Signature(x, y).Skip(1)))
                page.DrawLine(new PdfPoint(from.X, PageLayout.Height - from.Y), new PdfPoint(to.X, PageLayout.Height - to.Y), 1);
        }

        foreach (var stamp in layout.Stamps)
        {
            page.DrawCircle(new PdfPoint(stamp.CenterX, PageLayout.Height - stamp.CenterY), stamp.Radius * 2);
            page.AddText(stamp.Text, 7, new PdfPoint(stamp.CenterX - (PageFonts.Width(stamp.Text, 7, isBold: false) / 2), PageLayout.Height - stamp.CenterY), regular);
        }

        return document.Build();
    }

    private static byte[] ScannedPdf(MagickImage scan)
    {
        using var document = new PdfDocumentBuilder();

        scan.Rotate(-90);

        var page = document.AddPage(PageLayout.Height, PageLayout.Width);

        page.SetRotation(new PageRotationDegrees(90));
        page.AddJpeg(scan.ToByteArray(MagickFormat.Jpeg), new PdfRectangle(0, 0, PageLayout.Height, PageLayout.Width));

        return document.Build();
    }

    private static MagickImage Draw(PageLayout layout)
    {
        var image = new MagickImage(MagickColors.White, (uint)(PageLayout.Width * PixelsPerPoint), (uint)(PageLayout.Height * PixelsPerPoint));
        var drawables = new Drawables()
            .FillColor(Ink)
            .StrokeColor(MagickColors.Transparent);

        foreach (var text in layout.Texts)
        {
            drawables
                .Font(text.IsBold ? PageFonts.Bold : PageFonts.Regular)
                .FontPointSize(text.Size * PixelsPerPoint)
                .Text(text.X * PixelsPerPoint, text.Baseline * PixelsPerPoint, text.Text);
        }

        drawables
            .StrokeColor(Ink)
            .FillColor(MagickColors.Transparent);

        foreach (var line in layout.Lines)
            drawables.Line(line.FromX * PixelsPerPoint, line.FromY * PixelsPerPoint, line.ToX * PixelsPerPoint, line.ToY * PixelsPerPoint);

        foreach (var (x, y) in layout.Signatures)
            drawables.Polyline(Signature(x, y).Select(static point => new PointD(point.X * PixelsPerPoint, point.Y * PixelsPerPoint)));

        foreach (var stamp in layout.Stamps)
        {
            drawables
                .StrokeColor(StampInk)
                .FillColor(MagickColors.Transparent)
                .Circle(stamp.CenterX * PixelsPerPoint, stamp.CenterY * PixelsPerPoint, (stamp.CenterX + stamp.Radius) * PixelsPerPoint, stamp.CenterY * PixelsPerPoint)
                .StrokeColor(MagickColors.Transparent)
                .FillColor(StampInk)
                .Font(PageFonts.Regular)
                .FontPointSize(7 * PixelsPerPoint)
                .Text((stamp.CenterX - (PageFonts.Width(stamp.Text, 7, isBold: false) / 2)) * PixelsPerPoint, stamp.CenterY * PixelsPerPoint, stamp.Text);
        }

        drawables.Draw(image);

        return image;
    }

    private static IReadOnlyList<(double X, double Y)> Signature(double x, double y)
    {
        return [.. Enumerable.Range(0, 30).Select(step => (x + (step * 3.5), y + 14 + (11 * Math.Sin(step * 0.9) * Math.Cos(step * 0.31))))];
    }

    private static void Degrade(MagickImage image, SamplePageForm form)
    {
        Action<MagickImage> degrade = form switch
        {
            SamplePageForm.CleanScan or SamplePageForm.ScannedPdf => Scan,
            SamplePageForm.SkewedScan => ScanSkewed,
            SamplePageForm.Photo => Photograph,
            SamplePageForm.Fax => Fax,
            SamplePageForm.TextPdf => throw new ArgumentException("A PDF with letters is no picture.", nameof(form)),
            _ => throw new UnreachableException(),
        };

        degrade(image);
    }

    private static void Scan(MagickImage image)
    {
        image.AddNoise(NoiseType.Gaussian, 0.2);
        image.Quality = 85;
    }

    private static void ScanSkewed(MagickImage image)
    {
        image.BackgroundColor = MagickColors.White;
        image.Rotate(2.2);
        image.GaussianBlur(0, 0.9);
        image.ColorType = ColorType.Grayscale;
        image.InverseLevel(new Percentage(22), new Percentage(92));
        image.AddNoise(NoiseType.Gaussian, 0.8);
        image.Quality = 35;
    }

    private static void Fax(MagickImage image)
    {
        image.ColorType = ColorType.Grayscale;
        image.Resize(new Percentage(100 / 1.5));
        image.AddNoise(NoiseType.Gaussian, 1);
        image.Threshold(new Percentage(60));
    }

    // A page on a dark table, seen from an angle, with a shadow over one side.
    private static void Photograph(MagickImage image)
    {
        var (width, height) = (image.Width, image.Height);

        image.BackgroundColor = new MagickColor("#3a2c24");
        image.Extent(width + 260, height + 240, Gravity.Center);
        image.VirtualPixelMethod = VirtualPixelMethod.Background;

        // Each corner, from where to where.
        double[] corners =
        [
            130, 120, 190, 150,
            width + 130, 120, width + 90, 110,
            width + 130, height + 120, width + 150, height + 130,
            130, height + 120, 110, height + 70,
        ];

        image.Distort(DistortMethod.Perspective, corners);

        using var shadow = new MagickImage("gradient:#ffffff-#9a938a", image.Width, image.Height);

        image.Composite(shadow, CompositeOperator.Multiply);
        image.GaussianBlur(0, 1.1);
        image.Quality = 62;
    }
}
