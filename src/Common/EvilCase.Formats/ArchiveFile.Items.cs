using System.IO.Compression;
using EvilBrains.EvilCase.Api.Contract.Files;

namespace EvilBrains.EvilCase.Formats;

/// <content>
/// The files of an archive one at a time, without the whole archive in memory.
/// </content>
public static partial class ArchiveFile
{
    /// <summary>
    /// The files of the archive up to <see cref="MaxEntries"/>, folders left out; null when it is no readable archive.
    /// </summary>
    public static ArchiveListing? ListOrDefault(byte[] content)
    {
        try
        {
            using var archive = new ZipArchive(new MemoryStream(content, writable: false), ZipArchiveMode.Read);

            var files = archive.Entries
                .Where(static entry => !IsFolder(entry))
                .ToList();
            var left = MaxUncompressedBytes;
            var items = new List<ArchiveItem>();

            foreach (var entry in files.Take(MaxEntries))
            {
                var size = Measure(entry, left);

                // A file over the limit leaves the room to the ones behind it.
                if (size <= left)
                    left -= size;

                items.Add(new ArchiveItem(string.Join('/', Segments(entry)), size));
            }

            return new ArchiveListing(items, files.Count - items.Count);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            return null;
        }
    }

    /// <summary>
    /// The file of the number, from 1 in the order of <see cref="ListOrDefault"/>; null where the archive has none such,
    /// cannot be read, or the file is encrypted or inflates over the limit.
    /// </summary>
    public static ArchiveEntry? ReadItemOrDefault(byte[] content, int number)
    {
        try
        {
            using var archive = new ZipArchive(new MemoryStream(content, writable: false), ZipArchiveMode.Read);

            if (archive.Entries.Where(static entry => !IsFolder(entry)).ElementAtOrDefault(number - 1) is not { IsEncrypted: false } entry)
                return null;

            if (ReadWithin(entry, MaxUncompressedBytes) is not { } bytes)
                return null;

            var segments = Segments(entry);

            return new ArchiveEntry(string.Join('/', segments), segments[^1], bytes);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            return null;
        }
    }

    // A file that does not inflate keeps the size the archive claims; past the limit, one over it.
    private static long Measure(ZipArchiveEntry entry, long limit)
    {
        if (entry.IsEncrypted || entry.Length > limit)
            return entry.Length;

        try
        {
            using var stream = entry.Open();

            return Inflate(stream, limit, target: null) ?? (limit + 1);
        }
        catch (InvalidDataException)
        {
            return entry.Length;
        }
    }

    // Null past the limit: the declared size is the archive's claim, so the inflated bytes are counted.
    private static byte[]? ReadWithin(ZipArchiveEntry entry, long limit)
    {
        if (entry.Length > limit)
            return null;

        using var stream = entry.Open();
        using var bytes = new MemoryStream();

        return Inflate(stream, limit, bytes) is null ? null : bytes.ToArray();
    }

    private static long? Inflate(Stream stream, long limit, MemoryStream? target)
    {
        var buffer = new byte[81920];
        var size = 0L;
        int read;

        while ((read = stream.Read(buffer)) > 0)
        {
            size += read;

            if (size > limit)
                return null;

            target?.Write(buffer, 0, read);
        }

        return size;
    }

    private static bool IsFolder(ZipArchiveEntry entry)
    {
        return entry.FullName.Length == 0 || entry.FullName[^1] is '/' or '\\';
    }

    private static List<string> Segments(ZipArchiveEntry entry)
    {
        return entry.FullName
            .Split('/', '\\')
            .Select(static segment => FileNameRules.SafeFileName(segment, EntryFallback))
            .ToList();
    }
}
