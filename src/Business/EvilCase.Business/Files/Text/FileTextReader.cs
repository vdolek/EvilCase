using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.Data.DbContexts;
using EvilBrains.EvilCase.Domain.Files;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilCase.Business.Files.Text;

internal sealed class FileTextReader(IDbSession dbSession) : IFileTextReader
{
    private const int LastPossiblePage = int.MaxValue / FileLimits.TextPageLength;

    public async Task<FileTextResult> ReadFileText(Guid fileId, int? version, int? textVersion, int page, CancellationToken token)
    {
        var context = dbSession.Current;

        if (await context.FileVersions.ReadFileVersion(fileId, version, token) is not { } fileVersion)
            return FileTextFailure.FileNotFound;

        if (page is < 1 or > LastPossiblePage)
            return FileTextFailure.PageNotFound;

        var text = await context.FileTexts
            .AsNoTracking()
            .OfVersion(fileVersion.Id)
            .OfFileItself()
            .SingleOrDefaultAsync(token);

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
            State = state,
            Reason = reason,
            PdfPageCount = text?.PageCount,
            TextVersion = wording?.Item,
            Page = page,
            PageCount = pageCount,
            Text = wording?.Text,
        };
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
