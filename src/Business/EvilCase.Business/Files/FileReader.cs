using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.Business.Entities;
using EvilBrains.EvilCase.Business.Files.Signatures;
using EvilBrains.EvilCase.Business.Files.Text;
using EvilBrains.EvilCase.Data.DbContexts;
using EvilBrains.EvilCase.Files;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilCase.Business.Files;

internal sealed class FileReader(IDbSession dbSession, IFileBlobStore blobStore) : IFileReader
{
    private const string DefaultMediaType = "application/octet-stream";

    public async Task<FileListResponse?> ListActFiles(Guid actId, CancellationToken token)
    {
        var context = dbSession.Current;

        var actExists = await context.Acts.Exists(actId, token);
        if (!actExists)
            return null;

        var files = await context.FileAssets
            .OfAct(actId)
            .InUploadOrder()
            .AsListItems()
            .ToListAsync(token);

        return new FileListResponse { Items = DetachedSignatures.WithSignatureFiles(files) };
    }

    public async Task<FileDownload?> OpenFileContent(Guid fileId, int? version, CancellationToken token)
    {
        var fileVersion = await dbSession.Current.FileVersions.ReadFileVersion(fileId, version, token);
        if (fileVersion is null)
            return null;

        var content = blobStore.ReadFileBlob(fileVersion.StoragePath);
        if (content is null)
            return null;

        return new FileDownload
        {
            FileName = fileVersion.FileAsset!.FileName,
            MediaType = fileVersion.MediaType ?? DefaultMediaType,
            Content = content,
        };
    }

    public async Task<FileDownload?> OpenFilePart(Guid fileId, int? version, string part, CancellationToken token)
    {
        var context = dbSession.Current;

        var fileVersion = await context.FileVersions.ReadFileVersion(fileId, version, token);
        if (fileVersion is null)
            return null;

        // Only a part within the limits is listed, so nothing else is unpacked.
        var isListed = await context.FileTexts
            .OfVersion(fileVersion.Id)
            .OfPart(part)
            .AnyAsync(token);

        if (!isListed || await blobStore.ReadFileBlobBytes(fileVersion.StoragePath, fileVersion.SizeBytes, token) is not { } content)
            return null;

        if (FileContainer.ReadPartOrDefault(fileVersion.FileAsset!.FileName, content, part) is not { } found)
            return null;

        return new FileDownload
        {
            FileName = found.FileName,
            MediaType = DefaultMediaType,
            Content = new MemoryStream(found.Content, writable: false),
        };
    }

    public async Task<FileDownload?> OpenFileSignedRevision(Guid fileId, int? version, int number, CancellationToken token)
    {
        var fileVersion = await dbSession.Current.FileVersions.ReadFileVersion(fileId, version, token);
        if (fileVersion is null || fileVersion.SizeBytes > FileLimits.MaxReadBytes)
            return null;

        var content = await blobStore.ReadFileBlobBytes(fileVersion.StoragePath, fileVersion.SizeBytes, token);
        if (content is null || !PdfSignatures.IsPdf(content) || PdfSignatures.SignedRevisionLength(content, number) is not { } length)
            return null;

        return new FileDownload
        {
            FileName = fileVersion.FileAsset!.FileName,
            MediaType = fileVersion.MediaType ?? DefaultMediaType,
            Content = new MemoryStream(content, 0, (int)length, writable: false),
        };
    }

    public async Task<FileVersionListResponse?> ListFileVersions(Guid fileId, CancellationToken token)
    {
        var context = dbSession.Current;

        var fileExists = await context.FileAssets.Exists(fileId, token);
        if (!fileExists)
            return null;

        var items = await context.FileVersions
            .OfFile(fileId)
            .AsVersionItems(context.Users)
            .InNewestFirstOrder()
            .ToListAsync(token);

        return new FileVersionListResponse { Items = items };
    }
}
