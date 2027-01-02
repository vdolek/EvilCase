using System.IO.Compression;

namespace EvilBrains.EvilCase.Tests.Formats;

internal static class SyntheticZip
{
    public static byte[] Archive(params (string Name, byte[] Content)[] entries)
    {
        using var stream = new MemoryStream();

        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (name, content) in entries)
            {
                using var entry = archive.CreateEntry(name).Open();

                entry.Write(content);
            }
        }

        return stream.ToArray();
    }
}
