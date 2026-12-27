using System.Diagnostics;
using System.IO.Compression;
using System.Reflection;
using System.Text.Encodings.Web;
using System.Text.Json;
using EvilBrains.EvilCase.Api.Contract.Acts;
using EvilBrains.EvilCase.Api.Contract.Cases;
using EvilBrains.EvilCase.Api.Contract.Contacts;
using EvilBrains.EvilCase.Api.Contract.Lists;
using EvilBrains.EvilCase.Business.Acts;
using EvilBrains.EvilCase.Business.Cases;
using EvilBrains.EvilCase.Business.Comments;
using EvilBrains.EvilCase.Business.Contacts;
using EvilBrains.EvilCase.Business.Entities;
using EvilBrains.EvilCase.Business.Files;
using EvilBrains.EvilCase.Business.Labels;
using EvilBrains.EvilCase.Business.Tracing;
using EvilBrains.EvilCase.Data.DbContexts;
using EvilBrains.EvilCase.Domain.Users;
using EvilBrains.EvilCase.Files;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EvilBrains.EvilCase.Business.Export;

/// <summary>
/// Holds the outline of all cases and acts at once and reads the rest one case or act at a time.
/// </summary>
internal sealed class TenantExporter(
    IDbSession dbSession,
    IUserContext userContext,
    IFileBlobStore blobStore,
    TimeProvider timeProvider,
    ILogger<TenantExporter> logger) : ITenantExporter
{
    // Czech text stays readable; nothing renders these documents as HTML.
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private static readonly string ApplicationVersion = typeof(TenantExporter).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()!
        .InformationalVersion;

    public TenantExport CreateTenantExport()
    {
        var started = timeProvider.GetUtcNow();

        return new TenantExport { FileName = TenantExportLayout.ArchiveName(started), Started = started };
    }

    public async Task WriteTenantExport(TenantExport export, Stream target, CancellationToken token)
    {
        using var span = Spans.Source.StartActivity("Export tenant data");

        var context = dbSession.Current;
        var tenantId = userContext.TenantId;

        await using var snapshot = await dbSession.BeginSnapshot(token);

        var tenantName = await context.Tenants
            .WithId(tenantId)
            .Select(static tenant => tenant.Name)
            .SingleAsync(token);

        var cases = await context.Cases
            .InSortOrder(CaseSortKey.Date, ListSortDirection.Ascending)
            .AsOutlinedCases()
            .ToListAsync(token);
        var acts = await context.Acts
            .InSortOrder(ActSortKey.Date, ListSortDirection.Ascending)
            .AsOutlinedActs()
            .ToListAsync(token);
        var contacts = await context.Contacts
            .InSortOrder(ContactSortKey.Name, ListSortDirection.Ascending)
            .AsExportedContacts()
            .ToListAsync(token);
        var labels = await context.Labels
            .InListOrder()
            .AsExportedLabels()
            .ToListAsync(token);
        var versionCount = await context.FileVersions.CountAsync(token);

        var started = TimeZoneInfo.ConvertTime(export.Started, FileArchiveLayout.Prague);

        await using var zip = await ZipStreamWriter.Create(target, token);

        await this.WriteManifest(zip, export, tenantName, started, token);
        await WriteSchemas(zip, started, token);
        await zip.WriteFolder(TenantExportLayout.CasesFolder, started, token);
        await zip.WriteFolder(TenantExportLayout.ContactsFolder, started, token);
        await zip.WriteFolder(TenantExportLayout.LabelsFolder, started, token);

        var missing = await this.WriteCases(zip, cases, acts, token);

        await WriteContacts(zip, contacts, token);
        await WriteLabels(zip, labels, started, token);

        await zip.Complete(token);

        this.Report(span, new ExportCounts(cases.Count, acts.Count, contacts.Count, labels.Count, versionCount, missing, zip.BytesWritten));
    }

    private void Report(Activity? span, ExportCounts counts)
    {
        span?.SetTag("evilcase.CaseCount", counts.Cases);
        span?.SetTag("evilcase.ActCount", counts.Acts);
        span?.SetTag("evilcase.FileVersionCount", counts.FileVersions);
        span?.SetTag("evilcase.MissingBlobCount", counts.MissingBlobs);
        span?.SetTag("evilcase.ByteCount", counts.Bytes);

        logger.LogInformation(
            "Export of tenant {TenantId} finished: {CaseCount} cases, {ActCount} acts, {ContactCount} contacts, {LabelCount} labels, {FileVersionCount} file versions of which {MissingBlobCount} missing, {ByteCount} bytes",
            userContext.TenantId,
            counts.Cases,
            counts.Acts,
            counts.Contacts,
            counts.Labels,
            counts.FileVersions,
            counts.MissingBlobs,
            counts.Bytes);
    }

    private async Task WriteManifest(ZipStreamWriter zip, TenantExport export, string tenantName, DateTimeOffset lastWriteTime, CancellationToken token)
    {
        var manifest = new ExportManifest
        {
            FormatVersion = TenantExportLayout.FormatVersion,
            Exported = export.Started.UtcDateTime,
            ApplicationVersion = ApplicationVersion,
            TenantId = userContext.TenantId,
            TenantName = tenantName,
        };

        await WriteJson(zip, TenantExportLayout.ManifestName, lastWriteTime, manifest, token);
    }

    private static async Task WriteJson<TDocument>(ZipStreamWriter zip, string entryName, DateTimeOffset lastWriteTime, TDocument document, CancellationToken token)
    {
        await zip.WriteEntry(entryName, lastWriteTime, CompressionLevel.Optimal, async entryStream => await JsonSerializer.SerializeAsync(entryStream, document, Json, token), token);
    }

    private static async Task WriteSchemas(ZipStreamWriter zip, DateTimeOffset lastWriteTime, CancellationToken token)
    {
        var assembly = typeof(TenantExporter).Assembly;
        var names = assembly.GetManifestResourceNames()
            .Where(static name => name.StartsWith($"{TenantExportLayout.SchemasFolder}/", StringComparison.Ordinal))
            .Order(StringComparer.Ordinal);

        foreach (var name in names)
        {
            await using var schema = assembly.GetManifestResourceStream(name)!;

            await zip.WriteEntry(name, lastWriteTime, CompressionLevel.Optimal, async entryStream => await schema.CopyToAsync(entryStream, token), token);
        }
    }

    private static async Task WriteContacts(ZipStreamWriter zip, List<ExportedContact> contacts, CancellationToken token)
    {
        var names = FileArchiveLayout.ClaimedNames();

        foreach (var contact in contacts)
        {
            var path = $"{TenantExportLayout.ContactsFolder}/{FileArchiveLayout.ClaimFileName(names, TenantExportLayout.ContactDocumentName(contact.Name))}";

            await WriteJson(zip, path, FileArchiveLayout.PragueTime(contact.Updated ?? contact.Created), contact with { Path = path }, token);
        }
    }

    private static async Task WriteLabels(ZipStreamWriter zip, List<ExportedLabel> labels, DateTimeOffset lastWriteTime, CancellationToken token)
    {
        if (labels.Count == 0)
            return;

        await WriteJson(zip, $"{TenantExportLayout.LabelsFolder}/{TenantExportLayout.LabelsDocumentName}", lastWriteTime, new ExportedLabelList { Labels = labels }, token);
    }

    private static List<ExportedFile> ExportedFiles(List<ExportedVersionRow> rows, Dictionary<Guid, string?> entryPaths)
    {
        return
        [
            .. rows
                .GroupBy(static row => row.FileId)
                .Select(file => new ExportedFile
                {
                    FileId = file.Key,
                    FileName = file.First().FileName,
                    IsMain = file.First().FileIsMain,
                    Versions =
                    [
                        .. file.Select(row => new ExportedFileVersion
                        {
                            Number = row.Number,
                            SizeBytes = row.SizeBytes,
                            MediaType = row.MediaType,
                            Sha256 = row.ContentHash,
                            Created = row.Created,
                            UploaderEmail = row.UploaderEmail,
                            Path = entryPaths[row.FileVersionId],
                            Missing = entryPaths[row.FileVersionId] is null,
                            FirstVerification = row is { SignatureVerified: { } verified, SignatureValid: { } valid }
                                ? new ExportedFirstVerification { Verified = verified, Valid = valid }
                                : null,
                        }),
                    ],
                }),
        ];
    }

    /// <summary>
    /// The root cases, each with everything below it; answers how many blobs were missing.
    /// </summary>
    private async Task<int> WriteCases(ZipStreamWriter zip, List<OutlinedCase> cases, List<OutlinedAct> acts, CancellationToken token)
    {
        var subCases = cases.ToLookup(static @case => @case.ParentCaseId);
        var caseActs = acts.ToLookup(static act => act.CaseId);

        return await this.WriteCaseFolders(zip, subCases, caseActs, subCases[null], TenantExportLayout.CasesFolder, token);
    }

    private async Task<int> WriteCaseFolders(
        ZipStreamWriter zip,
        ILookup<Guid?, OutlinedCase> subCases,
        ILookup<Guid, OutlinedAct> caseActs,
        IEnumerable<OutlinedCase> cases,
        string path,
        CancellationToken token)
    {
        var names = FileArchiveLayout.ClaimedNames();
        var missing = 0;

        foreach (var @case in cases)
        {
            var name = FileArchiveLayout.ClaimFolderName(names, FileArchiveLayout.FolderName(@case.Date, @case.Title, FileArchiveLayout.CaseFolderFallback));

            missing += await this.WriteCaseFolder(zip, subCases, caseActs, @case, $"{path}/{name}", token);
        }

        return missing;
    }

    /// <summary>
    /// The case's document, its sub-cases and its acts; answers how many blobs were missing.
    /// </summary>
    private async Task<int> WriteCaseFolder(
        ZipStreamWriter zip,
        ILookup<Guid?, OutlinedCase> subCases,
        ILookup<Guid, OutlinedAct> caseActs,
        OutlinedCase @case,
        string path,
        CancellationToken token)
    {
        var context = dbSession.Current;

        var comments = await context.Comments
            .OnCase(@case.CaseId)
            .InDiaryOrder()
            .AsExportedComments(context.Users)
            .ToListAsync(token);

        var exported = await context.Cases.ReadExportedCase(@case.CaseId, token);

        await WriteJson(
            zip,
            $"{path}/{TenantExportLayout.CaseDocumentName}",
            FileArchiveLayout.PragueTime(exported.Updated ?? exported.Created),
            exported with { Comments = comments, Path = path },
            token);

        var missing = await this.WriteCaseFolders(zip, subCases, caseActs, subCases[@case.CaseId], $"{path}/{TenantExportLayout.CasesFolder}", token);

        var names = FileArchiveLayout.ClaimedNames();

        foreach (var act in caseActs[@case.CaseId])
        {
            var name = FileArchiveLayout.ClaimFolderName(names, FileArchiveLayout.FolderName(act.Date, act.Title, FileArchiveLayout.ActFolderFallback));

            missing += await this.WriteActFolder(zip, act, $"{path}/{TenantExportLayout.ActsFolder}/{name}", token);
        }

        return missing;
    }

    /// <summary>
    /// The act's document and its files. Every version goes in the files folder under the names "Stáhnout vše včetně
    /// verzí" gives them; a version whose blob is missing stays out of the archive and is marked in its file. Answers
    /// how many blobs were missing.
    /// </summary>
    private async Task<int> WriteActFolder(ZipStreamWriter zip, OutlinedAct act, string path, CancellationToken token)
    {
        var context = dbSession.Current;

        var rows = await context.FileVersions
            .OfActFiles(act.ActId)
            .InFileOrder()
            .AsExportedVersionRows(context.Users)
            .ToListAsync(token);

        var archived = rows.ConvertAll(static row => new ArchivedVersion
        {
            FileId = row.FileId,
            FileName = row.FileName,
            Number = row.Number,
            Created = row.Created,
            StoragePath = row.StoragePath,
        });

        var entries = FileArchiveLayout
            .Entries(archived, includeVersions: true)
            .ToDictionary(static entry => entry.StoragePath, StringComparer.Ordinal);

        var entryPaths = new Dictionary<Guid, string?>();

        foreach (var row in rows)
        {
            var entry = entries[row.StoragePath];
            var entryPath = $"{path}/{TenantExportLayout.FilesFolder}/{entry.EntryName}";

            await using var content = blobStore.ReadFileBlob(row.StoragePath);

            if (content is null)
            {
                logger.LogWarning("The blob of file version {FileVersionId} is missing; the export marks the version missing", row.FileVersionId);
                entryPaths[row.FileVersionId] = null;
                continue;
            }

            // Stored documents are mostly compressed already; the fastest level still shrinks text and XML.
            await zip.WriteEntry(entryPath, entry.Created, CompressionLevel.Fastest, async entryStream => await content.CopyToAsync(entryStream, token), token);
            entryPaths[row.FileVersionId] = entryPath;
        }

        var comments = await context.Comments
            .OnAct(act.ActId)
            .InDiaryOrder()
            .AsExportedComments(context.Users)
            .ToListAsync(token);

        var exported = await context.Acts.ReadExportedAct(act.ActId, token);

        await WriteJson(
            zip,
            $"{path}/{TenantExportLayout.ActDocumentName}",
            FileArchiveLayout.PragueTime(exported.Updated ?? exported.Created),
            exported with { Comments = comments, Files = ExportedFiles(rows, entryPaths), Path = path },
            token);

        return entryPaths.Values.Count(static entryPath => entryPath is null);
    }
}
