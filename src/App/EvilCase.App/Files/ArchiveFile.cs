using System.IO.Compression;
using EvilBrains.EvilCase.Api.Contract.Files;

namespace EvilBrains.EvilCase.App.Files;

/// <summary>
/// A ZIP or ASiC archive (asice, sce, asics, scs) as the preview lists it: its files, read whole within the limits.
/// </summary>
internal static class ArchiveFile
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
            var buffer = new byte[81920];

            foreach (var entry in archive.Entries)
            {
                if (entry.FullName.Length == 0 || entry.FullName[^1] is '/' or '\\')
                    continue;

                // The declared size is the archive's claim; the inflated bytes are counted.
                if (entry.Length > left)
                    return null;

                using var stream = entry.Open();
                using var bytes = new MemoryStream();
                int read;

                while ((read = stream.Read(buffer)) > 0)
                {
                    if (bytes.Length + read > left)
                        return null;

                    bytes.Write(buffer, 0, read);
                }

                left -= bytes.Length;

                var segments = entry.FullName.Split('/', '\\')
                    .Select(static segment => FileNameRules.SafeFileName(segment, EntryFallback))
                    .ToList();

                entries.Add(new ArchiveEntry(string.Join('/', segments), segments[^1], bytes.ToArray()));
            }

            return entries;
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            return null;
        }
    }
}
