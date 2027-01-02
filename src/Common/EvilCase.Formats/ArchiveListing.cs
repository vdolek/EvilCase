namespace EvilBrains.EvilCase.Formats;

/// <summary>
/// The first files of an archive in its order and how many more it holds.
/// </summary>
public sealed record ArchiveListing(IReadOnlyList<ArchiveItem> Items, int UnlistedItems);
