namespace EvilBrains.EvilCase.Business.Export;

internal sealed record ExportCounts(int Cases, int Acts, int Contacts, int Labels, int FileVersions, int MissingBlobs, long Bytes);
