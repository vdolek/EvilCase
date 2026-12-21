using System.IO.Compression;
using System.Text;
using EvilBrains.EvilCase.App.Files;

namespace EvilBrains.EvilCase.Tests.Frontend;

public class ArchiveFileTests
{
    [Test]
    public void ListsTheFilesInTheirOrderWithoutFolders()
    {
        var entries = ArchiveFile.ReadOrDefault(Zip(("Podklady/", ""), ("Podklady/Smlouva.pdf", "%PDF-1.4"), ("META-INF/manifest.xml", "<a/>")));

        var listed = entries?.Select(static entry => (entry.Path, entry.Name, Encoding.UTF8.GetString(entry.Content)));

        Assert.That(listed, Is.EqualTo([("Podklady/Smlouva.pdf", "Smlouva.pdf", "%PDF-1.4"), ("META-INF/manifest.xml", "manifest.xml", "<a/>")]));
    }

    [TestCase("../../etc/passwd", "soubor/soubor/etc/passwd", "passwd")]
    [TestCase("C:\\Windows\\win.ini", "C_/Windows/win.ini", "win.ini")]
    [TestCase("Faktura\u202Efdp.exe", "Faktura_fdp.exe", "Faktura_fdp.exe")]
    public void AnEntryNameNeverStepsOutOrDisguisesItsExtension(string entryName, string path, string name)
    {
        var entry = ArchiveFile.ReadOrDefault(Zip((entryName, "x")))?.Single();

        Assert.That((entry?.Path, entry?.Name), Is.EqualTo((path, name)));
    }

    [Test]
    public void AnArchiveOfMoreEntriesThanTheLimitIsNotListed()
    {
        var content = Zip([.. Enumerable.Range(0, ArchiveFile.MaxEntries + 1).Select(static index => ($"{index.ToString(CultureInfo.InvariantCulture)}.txt", ""))]);

        Assert.That(ArchiveFile.ReadOrDefault(content), Is.Null);
    }

    [Test]
    public void AnArchiveInflatingOverTheLimitIsNotListed()
    {
        const int half = (int)(ArchiveFile.MaxUncompressedBytes / 2) + 1;
        using var stream = new MemoryStream();

        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var name in new[] { "a.bin", "b.bin" })
            {
                using var entry = archive.CreateEntry(name).Open();

                entry.Write(new byte[half]);
            }
        }

        Assert.That(ArchiveFile.ReadOrDefault(stream.ToArray()), Is.Null, "the limit counts all files together");
    }

    [Test]
    public void ContentThatIsNoArchiveIsNotListed()
    {
        Assert.That(ArchiveFile.ReadOrDefault("PK no archive"u8.ToArray()), Is.Null);
    }

    private static byte[] Zip(params (string Name, string Text)[] entries)
    {
        using var stream = new MemoryStream();

        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (name, text) in entries)
            {
                using var writer = new StreamWriter(archive.CreateEntry(name).Open());

                writer.Write(text);
            }
        }

        return stream.ToArray();
    }
}
