using EvilBrains.EvilCase.Formats;

namespace EvilBrains.EvilCase.App.Files;

/// <summary>
/// A file opened from inside another: the outer file's content and name, the files it holds and which one shows.
/// </summary>
public sealed record OpenedInnerFile(byte[] OuterContent, string OuterName, IReadOnlyList<InnerFile> Files, bool FromArchive, int Index)
{
    public InnerFile Shown => this.Files[this.Index];
}
