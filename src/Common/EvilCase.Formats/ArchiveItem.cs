namespace EvilBrains.EvilCase.Formats;

/// <summary>
/// A file listed in an archive under its path there, with the size it inflates to.
/// </summary>
public sealed record ArchiveItem(string Path, long Size);
