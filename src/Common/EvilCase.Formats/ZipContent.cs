using System.IO.Compression;

namespace EvilBrains.EvilCase.Formats;

/// <summary>
/// A file that is a ZIP package under its own extension, such as a workbook.
/// </summary>
public static class ZipContent
{
    /// <summary>
    /// Whether the entries of the package inflate to more than the limit together; content that is no ZIP does not.
    /// Throws for a broken package.
    /// </summary>
    public static bool InflatesPast(byte[] content, long limit)
    {
        if (!IsZip(content))
            return false;

        using var archive = new ZipArchive(new MemoryStream(content, writable: false), ZipArchiveMode.Read);

        var buffer = new byte[81920];
        var left = limit;

        foreach (var entry in archive.Entries)
        {
            // The declared size is the package's claim; the inflated bytes are counted.
            using var stream = entry.Open();
            int read;

            while ((read = stream.Read(buffer)) > 0)
            {
                left -= read;

                if (left < 0)
                    return true;
            }
        }

        return false;
    }

    internal static bool IsZip(byte[] content)
    {
        return content is [0x50, 0x4b, ..];
    }
}
