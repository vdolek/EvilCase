namespace EvilBrains.EvilCase.App.Files;

/// <summary>
/// A file of a ZIP or ASiC archive; the path is the one the archive gives, each segment made safe to show.
/// </summary>
public sealed record ArchiveEntry(string Path, string Name, byte[] Content) : InnerFile(Name, Content);
