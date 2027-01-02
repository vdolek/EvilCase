using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.Business.Files.Text;
using EvilBrains.EvilCase.Data.DbContexts;
using EvilBrains.EvilCase.Data.Entities;
using EvilBrains.EvilCase.Domain.Files;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilCase.Business.Files;

internal static class FileListQuery
{
    public static IQueryable<FileAsset> OfAct(this IQueryable<FileAsset> files, Guid actId)
    {
        return files.Where(file => file.ActId == actId);
    }

    public static IQueryable<FileAsset> OfActs(this IQueryable<FileAsset> files, IReadOnlyList<Guid> actIds)
    {
        return files.Where(file => actIds.Contains(file.ActId));
    }

    public static IQueryable<FileAsset> InUploadOrder(this IQueryable<FileAsset> files)
    {
        return files.OrderBy(static file => file.Created).ThenBy(static file => file.Id);
    }

    /// <summary>
    /// The files carrying the name, ignoring case, compared as the unique name indexes compare it.
    /// </summary>
    public static IQueryable<FileAsset> Named(this IQueryable<FileAsset> files, string fileName)
    {
        return files.Where(file => DatabaseFunctions.FileNameKey(file.FileName) == DatabaseFunctions.FileNameKey(fileName));
    }

    /// <summary>
    /// Each file once, carrying its current version.
    /// </summary>
    public static IQueryable<FileListItem> AsListItems(this IQueryable<FileAsset> files)
    {
        return files
            .AsActFiles()
            .Select(static file => file.File);
    }

    /// <summary>
    /// Each file once, carrying its current version, with its act.
    /// </summary>
    public static IQueryable<ActFile> AsActFiles(this IQueryable<FileAsset> files)
    {
        return files.Select(static file => new ActFile
        {
            ActId = file.ActId,
            File = new FileListItem
            {
                FileId = file.Id,
                FileName = file.FileName,
                IsMain = file.IsMain,
                SizeBytes = file.Versions
                    .OrderByDescending(static version => version.Number)
                    .Select(static version => version.SizeBytes)
                    .First(),
                Created = file.Versions
                    .OrderByDescending(static version => version.Number)
                    .Select(static version => version.Created)
                    .First(),
                Version = file.Versions.Max(static version => version.Number),
                VersionCount = file.Versions.Count,

                // A version uploaded before texts were stored has no row.
                IsTextMissing = file.Versions
                    .OrderByDescending(static version => version.Number)
                    .Select(version => version.Texts.Count == 0
                        ? FileTextFormats.Patterns.Any(pattern => EF.Functions.ILike(file.FileName, pattern))
                        : version.Texts.Any(static text => text.State == FileTextState.NotTranscribed || text.State == FileTextState.Unreadable || text.FailedPages > 0))
                    .First(),
                IsFlagged = file.Versions
                    .OrderByDescending(static version => version.Number)
                    .Select(static version => version.Texts.Any(static text => text.Versions
                        .OrderByDescending(static wording => wording.Number)
                        .Select(static wording => wording.Screening)
                        .FirstOrDefault() == FileTextScreening.Flagged))
                    .First(),
                TextState = file.Versions
                    .OrderByDescending(static version => version.Number)
                    .Select(static version => version.Texts
                        .Where(static text => text.Part == "")
                        .Select(static text => (FileTextState?)text.State)
                        .FirstOrDefault())
                    .First(),
            },
        });
    }
}
