using Microsoft.Extensions.AI;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Annotations;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Graphics.Operations;
using UglyToad.PdfPig.Tokens;
using UglyToad.PdfPig.Writer;

namespace EvilBrains.EvilCase.Business.Files.Text;

/// <summary>
/// A page of a PDF for a model. A scanned page goes as its picture, in which the model sees about three times more detail than
/// in a PDF; any other page goes as a PDF of one page, which also gives the model its letters.
/// </summary>
internal static class PdfPageContent
{
    public const string PdfMediaType = "application/pdf";

    // How much of the page the picture of a scan takes.
    private const double MinCover = 0.8;

    private const double MaxCover = 1.1;

    // The provider takes a request of 32 MB, in which the page is Base64.
    private const int MaxPdfBytes = 20_000_000;

    /// <summary>
    /// The page of the document opened from the content. Throws where a model would get it without something a viewer shows.
    /// </summary>
    public static DataContent Read(PdfDocument document, byte[] content, int number)
    {
        if (HasUndrawnField(document, number))
            throw new InvalidDataException("A field of the form leaves its look to the viewer.");

        if (ScanOrDefault(document, number) is { } scan)
            return scan;

        var page = OnePage(document, number);

        return new(page.Length <= MaxPdfBytes ? page : OnePageWithItsPictures(content, number), PdfMediaType);
    }

    // With the annotations: the filled fields of a form and the look of a signature are among them.
    private static byte[] OnePage(PdfDocument document, int number)
    {
        using var builder = new PdfDocumentBuilder();

        builder.AddPage(document, number, new PdfDocumentBuilder.AddPageOptions { KeepAnnotations = true });

        return builder.Build();
    }

    /// <summary>
    /// The pages of many documents share one list of pictures, and each page alone would take all of them along.
    /// </summary>
    private static byte[] OnePageWithItsPictures(byte[] content, int number)
    {
        using var document = PdfDocument.Open(content);

        var page = document.GetPage(number);

        var drawn = page.Operations
            .OfType<InvokeNamedXObject>()
            .Select(static operation => operation.Name.Data)
            .ToHashSet(StringComparer.Ordinal);

        if (Resolve<DictionaryToken>(document, page.Dictionary, NameToken.Resources) is { } resources
            && Resolve<DictionaryToken>(document, resources, NameToken.Xobject) is { } pictures)
        {
            var used = pictures.Data
                .Where(picture => drawn.Contains(picture.Key))
                .Select(static picture => picture.Value)
                .ToHashSet();

            foreach (var unused in pictures.Data.Values.OfType<IndirectReferenceToken>().Where(picture => !used.Contains(picture)))
                document.Advanced.ReplaceIndirectObject(unused.Data, NullToken.Instance);
        }

        return OnePage(document, number);
    }

    /// <summary>
    /// A filled field without a stored look. A viewer draws it from its value; the page alone has nobody to do so.
    /// </summary>
    private static bool HasUndrawnField(PdfDocument document, int number)
    {
        try
        {
            return document.GetPage(number)
                .GetAnnotations()
                .Any(annotation => annotation is { Type: AnnotationType.Widget, HasNormalAppearance: false }
                    && !annotation.Flags.HasFlag(AnnotationFlags.Hidden)
                    && HasText(document, annotation.AnnotationDictionary));
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            return false;
        }
    }

    // The value can stand in a field above the widget.
    private static bool HasText(PdfDocument document, DictionaryToken field)
    {
        for (var level = 0; level < 10; level++)
        {
            if (Resolve<IDataToken<string>>(document, field, NameToken.V) is { } value and not NameToken)
                return !string.IsNullOrWhiteSpace(value.Data);

            if (Resolve<DictionaryToken>(document, field, NameToken.Parent) is not { } parent)
                return false;

            field = parent;
        }

        return false;
    }

    private static T? Resolve<T>(PdfDocument document, DictionaryToken dictionary, NameToken name)
        where T : class, IToken
    {
        if (!dictionary.TryGet(name, out var token))
            return null;

        return (token is IndirectReferenceToken reference ? document.Structure.GetObject(reference.Data)?.Data : token) as T;
    }

    private static DataContent? ScanOrDefault(PdfDocument document, int number)
    {
        try
        {
            var page = document.GetPage(number);

            return ScanOrDefault(page) is { } scan && TurnOrDefault(scan.BoundingBox) is { } turn && Encoded(scan) is { } content
                ? PageImage.Prepare(content, turn)
                : null;
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            // The page still goes as a PDF.
            return null;
        }
    }

    /// <summary>
    /// The picture that is all there is to see on the page. Letters behind a scan, which a scanner recognized, are not seen.
    /// </summary>
    private static IPdfImage? ScanOrDefault(Page page)
    {
        if (page.GetImages().ToList() is not [{ IsImageMask: false, MaskImage: null } image])
            return null;

        var cover = image.BoundingBox.Width * image.BoundingBox.Height / (page.Width * page.Height);

        var isAlone = page.Letters.All(static letter => letter.RenderingMode is TextRenderingMode.Neither or TextRenderingMode.NeitherClip || string.IsNullOrWhiteSpace(letter.Value))
            && page.Paths.All(static path => path is { IsFilled: false, IsStroked: false })
            && page.GetAnnotations().All(static annotation => !annotation.HasNormalAppearance);

        return isAlone && cover is > MinCover and < MaxCover ? image : null;
    }

    /// <summary>
    /// How far clockwise the page shows the picture turned; null where it is mirrored or turned by another angle.
    /// </summary>
    private static int? TurnOrDefault(PdfRectangle bounds)
    {
        var (rightX, rightY) = (bounds.BottomRight.X - bounds.BottomLeft.X, bounds.BottomRight.Y - bounds.BottomLeft.Y);
        var (upX, upY) = (bounds.TopLeft.X - bounds.BottomLeft.X, bounds.TopLeft.Y - bounds.BottomLeft.Y);

        if (rightX * upY <= rightY * upX)
            return null;

        var degrees = double.RadiansToDegrees(-Math.Atan2(rightY, rightX));
        var quarters = Math.Round(degrees / 90, MidpointRounding.AwayFromZero);

        return Math.Abs(degrees - (quarters * 90)) < 1 ? (int)(quarters * 90) : null;
    }

    // A JPEG as it is, where its colours are those a viewer without the PDF would show; anything else decoded.
    private static byte[]? Encoded(IPdfImage image)
    {
        var raw = image.RawMemory.ToArray();

        if (raw is [0xFF, 0xD8, 0xFF, ..])
            return image is { ColorSpaceDetails.NumberOfColorComponents: 1 or 3, Decode.Count: 0 } ? raw : null;

        return image.TryGetPng(out var png) ? png : null;
    }
}
