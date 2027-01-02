namespace EvilBrains.EvilCase.Business.Files.Text;

/// <summary>
/// The path of a part: the numbers of the files it is nested in, from the outermost, joined by a slash. The third entry of
/// the archive that is the second attachment is 2/3; the file itself has an empty path.
/// </summary>
internal static class FilePartPath
{
    /// <summary>
    /// The levels of files inside files that are unpacked.
    /// </summary>
    public const int MaxDepth = 3;

    public static int Depth(string path)
    {
        return path.Length == 0 ? 0 : path.Count('/') + 1;
    }

    public static string Of(string parent, int number)
    {
        return string.Create(CultureInfo.InvariantCulture, $"{Prefix(parent)}{number}");
    }

    public static bool IsInside(string path, string parent)
    {
        return path.Length > 0 && path.StartsWith(Prefix(parent), StringComparison.Ordinal);
    }

    public static IReadOnlyList<int> Numbers(string path)
    {
        return path.Length == 0 ? [] : [.. path.Split('/').Select(static number => int.Parse(number, NumberStyles.None, CultureInfo.InvariantCulture))];
    }

    private static string Prefix(string parent)
    {
        return parent.Length == 0 ? "" : parent + "/";
    }
}
