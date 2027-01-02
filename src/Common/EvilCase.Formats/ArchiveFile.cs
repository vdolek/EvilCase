using System.IO.Compression;
using EvilBrains.EvilCase.Api.Contract.Files;

namespace EvilBrains.EvilCase.Formats;

/// <summary>
/// A ZIP or ASiC archive (asice, sce, asics, scs) as the preview lists it: its files, read whole within the limits.
/// </summary>
public static partial class ArchiveFile
{
    /// <summary>
    /// The largest archive the preview reads, as for a data message.
    /// </summary>
    public const long MaxBytes = FileLimits.MaxReadBytes;

    /// <summary>
    /// The most entries, folders included, an archive may have to be listed.
    /// </summary>
    public const int MaxEntries = 1000;

    /// <summary>
    /// The most bytes all files of an archive may inflate to, as much as the largest stored file.
    /// </summary>
    public const long MaxUncompressedBytes = FileLimits.MaxUploadBytes;

    private const string EntryFallback = "soubor";

    /// <summary>
    /// The files of the archive in its order, folders left out; null when it is no readable archive or exceeds a limit.
    /// </summary>
    public static IReadOnlyList<ArchiveEntry>? ReadOrDefault(byte[] content)
    {
        if (content.Length > MaxBytes)
            return null;

        try
        {
            using var archive = new ZipArchive(new MemoryStream(content, writable: false), ZipArchiveMode.Read);

            if (archive.Entries.Count > MaxEntries)
                return null;

            var entries = new List<ArchiveEntry>();
            var left = MaxUncompressedBytes;

            foreach (var entry in archive.Entries)
            {
                if (IsFolder(entry))
                    continue;

                if (ReadWithin(entry, left) is not { } bytes)
                    return null;

                left -= bytes.Length;

                var segments = Segments(entry);

                entries.Add(new ArchiveEntry(string.Join('/', segments), segments[^1], bytes));
            }

            return entries;
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            return null;
        }
    }
}
