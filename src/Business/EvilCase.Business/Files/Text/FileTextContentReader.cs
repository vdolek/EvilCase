using EvilBrains.EvilCase.Data.DbContexts;
using EvilBrains.EvilCase.Data.Entities;
using EvilBrains.EvilCase.Domain.Files;
using EvilBrains.EvilCase.Files;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EvilBrains.EvilCase.Business.Files.Text;

internal sealed class FileTextContentReader(IDbSession dbSession, IFileBlobStore blobStore, ILogger<FileTextContentReader> logger) : IFileTextContentReader
{
    public async Task<FileTextContent> ReadContent(FileText text, CancellationToken token)
    {
        var version = await dbSession.Current.FileVersions
            .Include(static fileVersion => fileVersion.FileAsset)
            .AsNoTracking()
            .SingleOrDefaultAsync(fileVersion => fileVersion.Id == text.FileVersionId, token);

        // Deleted since it was taken; there is no row to write to either.
        if (version is null)
            return new FileTextOutcome { State = FileTextState.NoText };

        var fileName = version.FileAsset!.FileName;
        var fileFormat = FileTextFormats.Of(fileName);

        if (fileFormat == FileTextFormat.None || FileTextFormats.Of(text.PartName ?? fileName) == FileTextFormat.None)
            return new FileTextOutcome { State = FileTextState.NoText };

        if (version.SizeBytes > FileTextConverter.MaxBytes(fileFormat))
            return FileTextOutcome.Unreadable(FileTextReason.TooLarge);

        var blob = await blobStore.ReadFileBlobBytes(version.StoragePath, version.SizeBytes, token) ?? throw new IOException("The blob of the version is missing.");

        try
        {
            if (FileContainer.ReadPartOrDefault(fileName, blob, text.Part) is not { } content)
                return FileTextOutcome.Unreadable(FileTextReason.Damaged);

            return content.Content.Length > FileTextConverter.MaxBytes(FileTextFormats.Of(content.FileName))
                ? FileTextOutcome.Unreadable(FileTextReason.TooLarge)
                : content;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // The parser's message can quote the document.
            logger.LogWarning("The file around text {FileTextId} does not parse as its extension says", text.Id);

            return FileTextOutcome.Unreadable(FileTextReason.Damaged);
        }
    }
}
