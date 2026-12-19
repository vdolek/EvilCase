using EvilBrains.EvilCase.Business.Files;

namespace EvilBrains.EvilCase.Business.Export;

/// <summary>
/// The names in a tenant export (SDD-022).
/// </summary>
internal static class TenantExportLayout
{
    /// <summary>
    /// Raised with every change of the structure, together with the schemas in docs/export.
    /// </summary>
    public const int FormatVersion = 1;

    public const string ManifestName = "export.json";

    /// <summary>
    /// The root cases, and the sub-cases inside a case folder.
    /// </summary>
    public const string CasesFolder = "cases";

    public const string ActsFolder = "acts";

    public const string FilesFolder = "files";

    public const string ContactsFolder = "contacts";

    public const string LabelsFolder = "labels";

    public const string CaseDocumentName = "case.json";

    public const string ActDocumentName = "act.json";

    public const string LabelsDocumentName = "labels.json";

    public const string CaseFallback = "case";

    public const string ActFallback = "act";

    private const string ContactFallback = "contact";

    private const int MaxTitleLength = 40;

    private const int MaxContactNameLength = 80;

    public static string ArchiveName(DateTimeOffset started)
    {
        var date = TimeZoneInfo.ConvertTime(started, FileArchiveLayout.Prague).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        return $"EvilCase export {date}.zip";
    }

    /// <summary>
    /// "yyyy-MM-dd Title" of a case or an act, before any collision suffix.
    /// </summary>
    public static string FolderName(DateOnly date, string title, string fallback)
    {
        return $"{date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)} {FileArchiveLayout.Shortened(FileArchiveLayout.SafeEntryName(title, fallback), MaxTitleLength)}";
    }

    public static string ContactDocumentName(string name)
    {
        return FileArchiveLayout.Shortened(FileArchiveLayout.SafeEntryName(name, ContactFallback), MaxContactNameLength) + ".json";
    }
}
