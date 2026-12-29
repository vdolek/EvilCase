using EvilBrains.EvilCase.Business.Files;
using EvilBrains.EvilCase.Domain.Time;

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
    /// The JSON schemas of the format version, embedded from docs/export under these names.
    /// </summary>
    public const string SchemasFolder = "schemas/v1";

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

    private const string ContactFallback = "contact";

    private const int MaxContactNameLength = 80;

    public static string ArchiveName(DateTimeOffset started)
    {
        var date = TimeZoneInfo.ConvertTime(started, PragueTime.Zone).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        return $"EvilCase export {date}.zip";
    }

    public static string ContactDocumentName(string name)
    {
        return FileArchiveLayout.Shortened(FileArchiveLayout.SafeEntryName(name, ContactFallback), MaxContactNameLength) + ".json";
    }
}
