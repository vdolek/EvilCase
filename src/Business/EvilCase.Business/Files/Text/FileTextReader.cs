using EvilBrains.EvilCase.Ai;
using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.Business.Entities;
using EvilBrains.EvilCase.Data.DbContexts;
using EvilBrains.EvilCase.Domain.Files;
using EvilBrains.EvilCase.Files;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilCase.Business.Files.Text;

internal sealed class FileTextReader(IDbSession dbSession, IFileBlobStore blobStore, IAiGateway gateway) : IFileTextReader
{
    // A container stands right before its parts.
    private static readonly Comparer<IReadOnlyList<int>> PartOrder = Comparer<IReadOnlyList<int>>.Create(static (left, right) =>
    {
        foreach (var (first, second) in left.Zip(right))
        {
            if (first != second)
                return first.CompareTo(second);
        }

        return left.Count.CompareTo(right.Count);
    });

    private const int LastPossiblePage = int.MaxValue / FileLimits.TextPageLength;

    public async Task<FileTextResult> ReadFileText(Guid fileId, int? version, string part, int? textVersion, int page, CancellationToken token)
    {
        var context = dbSession.Current;

        if (await context.FileVersions.ReadFileVersion(fileId, version, token) is not { } fileVersion)
            return FileTextFailure.FileNotFound;

        if (page is < 1 or > LastPossiblePage)
            return FileTextFailure.PageNotFound;

        var text = await context.FileTexts
            .AsNoTracking()
            .OfVersion(fileVersion.Id)
            .OfPart(part)
            .SingleOrDefaultAsync(token);

        if (text is null && part.Length > 0)
            return FileTextFailure.PartNotFound;

        var wording = text is null ? null : await context.FileTextVersions
            .OfText(text.Id)
            .Numbered(textVersion)
            .ReadPage(context.Users, page, token);

        if (wording is null && textVersion is not null)
            return FileTextFailure.TextVersionNotFound;

        var pageCount = wording is null ? 0 : PageCount(wording.Item.Length);

        if (wording is not null && page > pageCount)
            return FileTextFailure.PageNotFound;

        var (state, reason) = text is null ? WithoutRow(fileVersion.FileAsset!.FileName) : (text.State, text.Reason);

        return new FileTextPage
        {
            FileId = fileId,
            FileName = fileVersion.FileAsset!.FileName,
            Version = fileVersion.Number,
            Part = part,
            PartName = text?.PartName,
            State = state,
            Reason = reason,
            PdfPageCount = text is null && FileTextFormats.Of(fileVersion.FileAsset.FileName) == FileTextFormat.Pdf ? await blobStore.CountPdfPages(fileVersion, part, token) : text?.PageCount,
            TextVersion = wording?.Item.WithModelName(gateway),
            Page = page,
            PageCount = pageCount,
            Text = wording?.Text,
        };
    }

    public async Task<FileTextListResponse?> ListFileTexts(Guid fileId, int? version, CancellationToken token)
    {
        var context = dbSession.Current;

        if (await context.FileVersions.ReadFileVersion(fileId, version, token) is not { } fileVersion)
            return null;

        var fileName = fileVersion.FileAsset!.FileName;

        var rows = await context.FileTexts
            .AsNoTracking()
            .OfVersion(fileVersion.Id)
            .AsRows()
            .ToListAsync(token);

        return new FileTextListResponse
        {
            Version = fileVersion.Number,
            IsUnpacked = rows.Count == 0
                ? !FileTextFormats.IsContainer(fileName)
                : !rows.Exists(static row => row.Text is { IsContainer: true, State: FileTextState.Pending }),
            Items = Items(rows, fileName, fileVersion.SizeBytes),
        };
    }

    public async Task<FileTextVersionListResult> ListFileTextVersions(Guid fileId, int? version, string part, CancellationToken token)
    {
        var context = dbSession.Current;

        if (await context.FileVersions.ReadFileVersion(fileId, version, token) is not { } fileVersion)
            return FileTextFailure.FileNotFound;

        var text = context.FileTexts
            .OfVersion(fileVersion.Id)
            .OfPart(part);

        if (part.Length > 0 && !await text.AnyAsync(token))
            return FileTextFailure.PartNotFound;

        var items = await text
            .SelectMany(static row => row.Versions)
            .OrderByDescending(static wording => wording.Number)
            .AsItems(context.Users)
            .ToListAsync(token);

        return new FileTextVersionListResponse { Items = items.ConvertAll(item => item.WithModelName(gateway)) };
    }

    public async Task<MissingFileTextListResponse> ListMissingFileTexts(MissingFileTextListRequest request, CancellationToken token)
    {
        var context = dbSession.Current;

        var files = context.FileAssets
            .Where(file => request.CaseId == null || file.Act!.CaseId == request.CaseId)
            .AsActFiles()
            .Where(static file => file.File.IsTextMissing);

        var total = await files.CountAsync(token);

        // Ids are version 7, so their order is the one of the uploads.
        var page = await files
            .Join(
                context.Acts,
                static file => file.ActId,
                static act => act.Id,
                static (file, act) => new { file.File, Act = act, CaseTitle = act.Case!.Title })
            .OrderBy(static file => file.File.FileId)
            .InPage(request.Skip, request.Take)
            .Select(file => new
            {
                file.File,
                file.Act,
                file.CaseTitle,
                VersionId = context.FileVersions
                    .Where(version => version.FileAssetId == file.File.FileId)
                    .Where(version => version.Number == file.File.Version)
                    .Select(static version => version.Id)
                    .First(),
            })
            .ToListAsync(token);

        var versionIds = page.ConvertAll(static file => file.VersionId);

        var rows = await context.FileTexts
            .AsNoTracking()
            .Where(text => versionIds.Contains(text.FileVersionId))
            .AsRows()
            .ToListAsync(token);

        var rowsOfVersion = rows.ToLookup(static row => row.Text.FileVersionId);

        return new MissingFileTextListResponse
        {
            Items = page.ConvertAll(file => new MissingFileTextItem
            {
                FileId = file.File.FileId,
                FileName = file.File.FileName,
                Version = file.File.Version,
                ActId = file.Act.Id,
                ActTitle = file.Act.Title,
                CaseId = file.Act.CaseId,
                CaseTitle = file.CaseTitle,
                Texts = [.. Items([.. rowsOfVersion[file.VersionId]], file.File.FileName, file.File.SizeBytes).Where(static item => item.IsTextMissing)],
            }),
            TotalCount = total,
        };
    }

    private static IReadOnlyList<FileTextListItem> Items(IReadOnlyCollection<FileTextRow> rows, string fileName, long sizeBytes)
    {
        if (rows.Count == 0)
        {
            var (state, reason) = WithoutRow(fileName);

            return [new FileTextListItem { Part = "", Name = fileName, SizeBytes = sizeBytes, State = state, Reason = reason, IsTextMissing = IsMissing(state) }];
        }

        return
        [
            .. rows
                .OrderBy(static row => FilePartPath.Numbers(row.Text.Part), PartOrder)
                .Select(row => new FileTextListItem
                {
                    Part = row.Text.Part,
                    Name = row.Text.PartName ?? fileName,
                    SizeBytes = row.Text.PartSizeBytes ?? sizeBytes,
                    State = row.Text.State,
                    Reason = row.Text.Reason,
                    IsTextMissing = IsMissing(row.Text.State) || row.Text.FailedPages > 0,
                    PdfPageCount = row.Text.PageCount,
                    TextVersion = row.Number,
                    Source = row.Source,
                    Length = row.Length,
                    FlagReason = row.FlagReason,
                    LeftOutParts = row.Text.LeftOutParts,
                }),
        ];
    }

    private static bool IsMissing(FileTextState state)
    {
        return state is FileTextState.NotTranscribed or FileTextState.Unreadable;
    }

    // A version uploaded before texts were stored has no row.
    private static (FileTextState State, FileTextReason? Reason) WithoutRow(string fileName)
    {
        return FileTextFormats.Of(fileName) == FileTextFormat.None
            ? (FileTextState.NoText, null)
            : (FileTextState.NotTranscribed, FileTextReason.UploadedEarlier);
    }

    /// <summary>
    /// The pages of <see cref="FileLimits.TextPageLength"/> characters a text of the length has.
    /// </summary>
    internal static int PageCount(int length)
    {
        return Math.Max(1, (length + FileLimits.TextPageLength - 1) / FileLimits.TextPageLength);
    }
}
