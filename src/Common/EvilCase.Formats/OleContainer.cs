using OpenMcdf;

namespace EvilBrains.EvilCase.Formats;

/// <summary>
/// The storages of an OLE container, which hold one another like folders.
/// </summary>
internal static class OleContainer
{
    public static bool IsNestedPast(byte[] content, int maxDepth)
    {
        using var root = RootStorage.Open(new MemoryStream(content, writable: false));

        var level = new List<Storage> { root };

        for (var depth = 0; level.Count > 0; depth++)
        {
            if (depth > maxDepth)
                return true;

            level = level
                .SelectMany(static storage => storage.EnumerateEntries()
                    .Where(static entry => entry.Type == EntryType.Storage)
                    .Select(entry => storage.OpenStorage(entry.Name)))
                .ToList();
        }

        return false;
    }
}
