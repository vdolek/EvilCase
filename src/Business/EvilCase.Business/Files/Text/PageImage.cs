using System.Text;
using ImageMagick;
using Microsoft.Extensions.AI;

namespace EvilBrains.EvilCase.Business.Files.Text;

/// <summary>
/// A picture the way a model reads it: upright, in a format the provider takes and no larger than the model looks at.
/// </summary>
internal static class PageImage
{
    /// <summary>
    /// The longer edge in pixels; a larger picture is scaled down by the provider anyway.
    /// </summary>
    public const int MaxEdge = 2576;

    // The provider takes 10 MB of Base64.
    private const int MaxBytes = 7_000_000;

    // The formats the provider takes as they are. A GIF is not among them, because it can be animated.
    private static readonly Dictionary<MagickFormat, string> MediaTypes = new()
    {
        [MagickFormat.Jpeg] = "image/jpeg",
        [MagickFormat.Png] = "image/png",
        [MagickFormat.WebP] = "image/webp",
    };

    // The limits hold for the whole process, so large pictures side by side would fail where each alone passes.
    private static readonly Lock Gate = new();

    static PageImage()
    {
        // A picture of 100 megapixels fits; one made to eat the memory fails.
        ResourceLimits.Memory = 1_000_000_000;
        ResourceLimits.Disk = 0;
        ResourceLimits.Width = 30_000;
        ResourceLimits.Height = 30_000;
    }

    /// <summary>
    /// The picture turned clockwise by the degrees, or as its camera says where none are given. One that needs no change goes as it
    /// is. Throws where it does not read.
    /// </summary>
    public static DataContent Prepare(byte[] content, int? clockwise = null)
    {
        lock (Gate)
            return Convert(content, clockwise);
    }

    private static DataContent Convert(byte[] content, int? clockwise)
    {
        // The format is told here and not by the library, which would try formats nobody asked for.
        var format = FormatOf(content) ?? throw new InvalidDataException("The content is no picture of a known format.");

        var settings = new MagickReadSettings { Format = format, FrameIndex = 0, FrameCount = 1 };
        var info = new MagickImageInfo(content, settings);

        var isLarge = Math.Max(info.Width, info.Height) > MaxEdge;

        var isReady = clockwise is null or 0
            && info.Orientation is Orientation.Undefined or Orientation.TopLeft
            && !isLarge
            && content.Length <= MaxBytes;

        if (isReady && MediaTypes.TryGetValue(format, out var mediaType))
            return new(content, mediaType);

        // Lets the decoder skip the detail that the resize would drop. It enlarges a small picture.
        if (isLarge)
            settings.SetDefine(MagickFormat.Jpeg, "size", $"{MaxEdge}x{MaxEdge}");

        using var image = new MagickImage(content, settings);

        if (clockwise is { } degrees)
            image.Rotate(degrees);
        else
            image.AutoOrient();

        image.ResetPage();

        // Never enlarges.
        image.Resize(new MagickGeometry(MaxEdge, MaxEdge) { Greater = true });
        image.BackgroundColor = MagickColors.White;
        image.Alpha(AlphaAction.Remove);
        image.Strip();

        return Write(image, isLossless: format is MagickFormat.Png or MagickFormat.Gif or MagickFormat.Bmp);
    }

    // JPEG would blur the letters of a picture that had none of its artefacts.
    private static DataContent Write(MagickImage image, bool isLossless)
    {
        if (isLossless && image.ToByteArray(MagickFormat.Png) is { Length: <= MaxBytes } png)
            return new(png, "image/png");

        image.Quality = 90;

        return new(image.ToByteArray(MagickFormat.Jpeg), "image/jpeg");
    }

    // By the first bytes, because a name often carries the extension of another format.
    private static MagickFormat? FormatOf(ReadOnlySpan<byte> content)
    {
        // The container of HEIC, HEIF and AVIF names its format after the size of its first box; WebP stands in a RIFF file.
        var start = Encoding.Latin1.GetString(content[..Math.Min(content.Length, 12)]);
        var container = start[Math.Min(start.Length, 4)..];

        return start switch
        {
            _ when start.StartsWith("\u00FF\u00D8\u00FF", StringComparison.Ordinal) => MagickFormat.Jpeg,
            _ when start.StartsWith("\u0089PNG", StringComparison.Ordinal) => MagickFormat.Png,
            _ when start.StartsWith("GIF8", StringComparison.Ordinal) => MagickFormat.Gif,
            _ when start.StartsWith("BM", StringComparison.Ordinal) => MagickFormat.Bmp,
            _ when start.StartsWith("RIFF", StringComparison.Ordinal) && start.EndsWith("WEBP", StringComparison.Ordinal) => MagickFormat.WebP,
            _ when container.StartsWith("ftypavi", StringComparison.Ordinal) => MagickFormat.Avif,
            _ when container.StartsWith("ftyp", StringComparison.Ordinal) => MagickFormat.Heic,
            _ => null,
        };
    }
}
