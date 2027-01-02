using ImageMagick.Drawing;

namespace EvilBrains.EvilCase.Evals.Generator;

/// <summary>
/// The serif of the system: Liberation Serif on Linux, Times New Roman on Windows.
/// </summary>
internal static class PageFonts
{
    private const string LinuxFolder = "/usr/share/fonts/truetype/liberation";

    public static string Regular { get; } = Find("LiberationSerif-Regular.ttf", "times.ttf");

    public static string Bold { get; } = Find("LiberationSerif-Bold.ttf", "timesbd.ttf");

    public static double Width(string text, double size, bool isBold)
    {
        return new Drawables()
            .Font(isBold ? Bold : Regular)
            .FontPointSize(size)
            .FontTypeMetrics(text) is { } metrics
            ? metrics.TextWidth
            : throw new InvalidOperationException("The text was not measured.");
    }

    private static string Find(string linux, string windows)
    {
        string[] candidates = [Path.Combine(LinuxFolder, linux), Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), windows)];

        return candidates.FirstOrDefault(File.Exists) ?? throw new InvalidOperationException("The samples are drawn with Liberation Serif; install the package fonts-liberation.");
    }
}
