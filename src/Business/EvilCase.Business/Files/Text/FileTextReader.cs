using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.Data.DbContexts;
using EvilBrains.EvilCase.Domain.Files;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilCase.Business.Files.Text;

internal sealed class FileTextReader(IDbSession dbSession) : IFileTextReader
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
            PdfPageCount = text?.PageCount,
            TextVersion = wording?.Item,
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
            .Select(static text => new
            {
                Text = text,
                Current = text.Versions
                    .OrderByDescending(static wording => wording.Number)
                    .Select(static wording => new { wording.Source, wording.Length })
                    .FirstOrDefault(),
            })
            .ToListAsync(token);

        if (rows.Count == 0)
        {
            var (state, reason) = WithoutRow(fileName);

            return new FileTextListResponse
            {
                Version = fileVersion.Number,
                IsUnpacked = !FileTextFormats.IsContainer(fileName),
                Items = [new FileTextListItem { Part = "", Name = fileName, SizeBytes = fileVersion.SizeBytes, State = state, Reason = reason, IsTextMissing = IsMissing(state) }],
            };
        }

        var items = rows
            .OrderBy(static row => FilePartPath.Numbers(row.Text.Part), PartOrder)
            .Select(row => new FileTextListItem
            {
                Part = row.Text.Part,
                Name = row.Text.PartName ?? fileName,
                SizeBytes = row.Text.PartSizeBytes ?? fileVersion.SizeBytes,
                State = row.Text.State,
                Reason = row.Text.Reason,
                IsTextMissing = IsMissing(row.Text.State),
                PdfPageCount = row.Text.PageCount,
                Source = row.Current?.Source,
                Length = row.Current?.Length,
                LeftOutParts = row.Text.LeftOutParts,
            });

        return new FileTextListResponse
        {
            Version = fileVersion.Number,
            IsUnpacked = !rows.Exists(static row => row.Text is { IsContainer: true, State: FileTextState.Pending }),
            Items = [.. items],
        };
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
