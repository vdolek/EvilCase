using System.Data.Common;
using System.Threading.Channels;
using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.Business.Entities;
using EvilBrains.EvilCase.Business.Files.Signatures;
using EvilBrains.EvilCase.Data;
using EvilBrains.EvilCase.Data.DbContexts;
using EvilBrains.EvilCase.Data.Entities;
using EvilBrains.EvilCase.Domain.Users;
using EvilBrains.EvilCase.Files;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EvilBrains.EvilCase.Business.Files;

internal sealed class FileWriter(IDbSession dbSession, IFileBlobStore blobStore, IUserContext userContext, Channel<FileSignatureCheck> signatureChecks, ILogger<FileWriter> logger) : IFileWriter
{
    /// <summary>
    /// The unique indexes settle a race for a file name, a version number or the main file; a loser retries.
    /// </summary>
    private const int Attempts = 5;

    public async Task<UploadFileResult> UploadActFile(Guid actId, FileUpload upload, CancellationToken token)
    {
        var context = dbSession.Current;

        var actExists = await context.Acts.Exists(actId, token);
        if (!actExists)
            return UploadFileFailure.ActNotFound;

        var actFiles = context.FileAssets.OfAct(actId);
        var fileVersionId = Guid.CreateVersion7();

        // The blob is written before the row it backs; a blob orphaned by a failed write or an unchanged upload is tolerated (SDD-012).
        var blob = await blobStore.WriteFileBlob(userContext.TenantId, fileVersionId, upload.Content, token);

        for (var attempt = 1; attempt <= Attempts; attempt++)
        {
            var existingFileId = await actFiles
                .Named(upload.FileName)
                .Select(static file => (Guid?)file.Id)
                .SingleOrDefaultAsync(token);

            try
            {
                if (existingFileId is null)
                {
                    // The first file of an empty act is its main file.
                    var file = new FileAsset { ActId = actId, FileName = upload.FileName, IsMain = !await actFiles.AnyAsync(token) };

                    context.FileAssets.Add(file);
                    context.FileVersions.Add(NewVersion(file.Id, 1, fileVersionId, upload.MediaType, blob));
                    await context.SaveChangesAsync(token);

                    logger.LogInformation("File {FileAssetId} was stored on act {ActId}, {SizeBytes} bytes", file.Id, actId, blob.SizeBytes);

                    await this.QueueSignatureChecks(actId, file.Id, upload.FileName, number: 1, token);

                    return new UploadedFile { Kind = UploadKind.Uploaded, File = await this.ReadListItem(file.Id, token) };
                }

                if (await this.SaveNextVersion(existingFileId.Value, fileVersionId, upload.MediaType, blob, token) is not { } kind)
                    continue; // deleted since it was found; the next attempt stores a new file

                return new UploadedFile { Kind = kind, File = await this.ReadListItem(existingFileId.Value, token) };
            }
            catch (DbUpdateException exception) when (attempt < Attempts && exception.IsUniqueViolation())
            {
                this.ForgetLostRace();
            }
        }

        throw new InvalidOperationException("The upload lost every race for its file name.");
    }

    public async Task<FileVersionUploadResult> UploadFileVersion(Guid fileId, FileUpload upload, CancellationToken token)
    {
        var context = dbSession.Current;

        var fileName = await context.FileAssets
            .WithId(fileId)
            .Select(static file => file.FileName)
            .SingleOrDefaultAsync(token);

        if (fileName is null)
            return FileVersionUploadFailure.FileNotFound;

        if (!FileNameRules.SameExtension(fileName, upload.FileName))
            return FileVersionUploadFailure.ExtensionMismatch;

        return await this.StoreNextVersion(fileId, upload.MediaType, upload.Content, token);
    }

    public async Task<FileVersionUploadResult> RestoreFileVersion(Guid fileId, int number, CancellationToken token)
    {
        var restored = await dbSession.Current.FileVersions.ReadFileVersion(fileId, number, token);
        if (restored is null)
            return FileVersionUploadFailure.VersionNotFound;

        await using var content = blobStore.ReadFileBlob(restored.StoragePath);
        if (content is null)
            return FileVersionUploadFailure.VersionNotFound;

        var result = await this.StoreNextVersion(fileId, restored.MediaType, content, token);
        if (result is UploadedFile { Kind: UploadKind.VersionAdded } added)
            logger.LogInformation("File version {FileVersionNumber} of {FileAssetId} was restored as version {RestoredAsNumber}", number, fileId, added.File.Version);

        return result;
    }

    public async Task<FileVersionDeleteOutcome> DeleteFileVersion(Guid fileId, int number, CancellationToken token)
    {
        var context = dbSession.Current;

        await using var transaction = await dbSession.BeginTransaction(token);

        // A no-op update locks the file's row, so two deletes of its last two versions run one after the other.
        var files = await context.FileAssets
            .WithId(fileId)
            .ExecuteUpdateAsync(static setters => setters.SetProperty(static file => file.FileName, static file => file.FileName), token);

        if (files == 0)
            return FileVersionDeleteOutcome.NotFound;

        var versions = context.FileVersions.OfFile(fileId);

        if (!await versions.AnyAsync(version => version.Number == number, token))
            return FileVersionDeleteOutcome.NotFound;

        if (await versions.CountAsync(token) == 1)
            return FileVersionDeleteOutcome.LastVersion;

        await versions
            .Where(version => version.Number == number)
            .ExecuteDeleteAsync(token);

        await transaction.CommitAsync(token);

        logger.LogInformation("File version {FileVersionNumber} of {FileAssetId} was removed", number, fileId);

        return FileVersionDeleteOutcome.Deleted;
    }

    public async Task<FileRenameOutcome> RenameFile(Guid fileId, string fileName, CancellationToken token)
    {
        var files = dbSession.Current.FileAssets;

        var actId = await files
            .WithId(fileId)
            .Select(static file => (Guid?)file.ActId)
            .SingleOrDefaultAsync(token);

        if (actId is null)
            return FileRenameOutcome.NotFound;

        var taken = await files
            .OfAct(actId.Value)
            .Named(fileName)
            .Where(file => file.Id != fileId)
            .AnyAsync(token);

        if (taken)
            return FileRenameOutcome.NameTaken;

        int rows;

        try
        {
            rows = await files
                .WithId(fileId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(static file => file.FileName, fileName), token);
        }
        catch (DbException exception) when (exception.IsUniqueViolation())
        {
            // The name was taken between the check above and this update.
            return FileRenameOutcome.NameTaken;
        }

        if (rows == 0)
            return FileRenameOutcome.NotFound;

        logger.LogInformation("File {FileAssetId} was renamed on act {ActId}", fileId, actId.Value);

        return FileRenameOutcome.Renamed;
    }

    public async Task<MainFileOutcome> SetMainFile(Guid fileId, CancellationToken token)
    {
        var files = dbSession.Current.FileAssets;

        for (var attempt = 1; ; attempt++)
        {
            await using var transaction = await dbSession.BeginTransaction(token);

            var actId = await files
                .WithId(fileId)
                .Select(static file => (Guid?)file.ActId)
                .SingleOrDefaultAsync(token);

            if (actId is null)
                return MainFileOutcome.NotFound;

            try
            {
                await files
                    .OfAct(actId.Value)
                    .Where(static other => other.IsMain)
                    .Where(other => other.Id != fileId)
                    .ExecuteUpdateAsync(static setters => setters.SetProperty(static other => other.IsMain, valueExpression: false), token);

                await files
                    .WithId(fileId)
                    .Where(static main => !main.IsMain)
                    .ExecuteUpdateAsync(static setters => setters.SetProperty(static main => main.IsMain, valueExpression: true), token);

                await transaction.CommitAsync(token);

                logger.LogInformation("File {FileAssetId} was made the main file", fileId);

                return MainFileOutcome.Changed;
            }
            catch (DbException exception) when (attempt < Attempts && exception.IsUniqueViolation())
            {
                logger.LogWarning("A concurrent change took the main file mark; making file {FileAssetId} main retries", fileId);
            }
        }
    }

    public async Task<MainFileOutcome> UnsetMainFile(Guid fileId, CancellationToken token)
    {
        var files = dbSession.Current.FileAssets;

        if (!await files.Exists(fileId, token))
            return MainFileOutcome.NotFound;

        var rows = await files
            .WithId(fileId)
            .Where(static file => file.IsMain)
            .ExecuteUpdateAsync(static setters => setters.SetProperty(static file => file.IsMain, valueExpression: false), token);

        if (rows > 0)
            logger.LogInformation("File {FileAssetId} is no longer the main file", fileId);

        return MainFileOutcome.Changed;
    }

    public async Task<DeleteOutcome> DeleteFile(Guid fileId, CancellationToken token)
    {
        var files = dbSession.Current.FileAssets;

        await using var transaction = await dbSession.BeginTransaction(token);

        var actId = await files
            .WithId(fileId)
            .Select(static file => (Guid?)file.ActId)
            .SingleOrDefaultAsync(token);

        if (actId is null)
            return DeleteOutcome.NotFound;

        var actFiles = files.OfAct(actId.Value);

        // Each delete checks the mark on the row it deletes, so the promotion follows the mark the file had.
        var wasMain = await actFiles
            .WithId(fileId)
            .Where(static file => file.IsMain)
            .ExecuteDeleteAsync(token) > 0;

        if (wasMain)
        {
            await actFiles
                .Where(_ => !actFiles.Any(static other => other.IsMain))
                .InUploadOrder()
                .Take(1)
                .ExecuteUpdateAsync(static setters => setters.SetProperty(static file => file.IsMain, valueExpression: true), token);
        }
        else
        {
            var rows = await actFiles
                .WithId(fileId)
                .ExecuteDeleteAsync(token);

            if (rows == 0)
                return DeleteOutcome.NotFound;
        }

        await transaction.CommitAsync(token);

        logger.LogInformation("File {FileAssetId} was removed from act {ActId}", fileId, actId.Value);

        return DeleteOutcome.Deleted;
    }

    // TenantId and UserId are stamped by UserWriteInterceptor.
    private static FileVersion NewVersion(Guid fileAssetId, int number, Guid fileVersionId, string? mediaType, FileBlobInfo blob)
    {
        return new FileVersion
        {
            Id = fileVersionId,
            FileAssetId = fileAssetId,
            Number = number,
            ContentHash = blob.ContentHash,
            SizeBytes = blob.SizeBytes,
            MediaType = mediaType,
            StoragePath = blob.StoragePath,
        };
    }

    private async Task<FileVersionUploadResult> StoreNextVersion(Guid fileId, string? mediaType, Stream content, CancellationToken token)
    {
        var fileVersionId = Guid.CreateVersion7();

        // The blob is written before the row it backs; a blob orphaned by a failed write or an unchanged upload is tolerated (SDD-012).
        var blob = await blobStore.WriteFileBlob(userContext.TenantId, fileVersionId, content, token);

        for (var attempt = 1; ; attempt++)
        {
            try
            {
                if (await this.SaveNextVersion(fileId, fileVersionId, mediaType, blob, token) is not { } kind)
                    return FileVersionUploadFailure.FileNotFound;

                return new UploadedFile { Kind = kind, File = await this.ReadListItem(fileId, token) };
            }
            catch (DbUpdateException exception) when (attempt < Attempts && exception.IsUniqueViolation())
            {
                this.ForgetLostRace();
            }
        }
    }

    /// <summary>
    /// Saves the blob as the file's next version, numbered after its highest; content equal to the current version saves nothing.
    /// Null where the file is gone.
    /// </summary>
    private async Task<UploadKind?> SaveNextVersion(Guid fileId, Guid fileVersionId, string? mediaType, FileBlobInfo blob, CancellationToken token)
    {
        var context = dbSession.Current;

        var current = await context.FileVersions.ReadFileVersion(fileId, version: null, token);
        if (current is null)
            return null;

        if (string.Equals(current.ContentHash, blob.ContentHash, StringComparison.Ordinal))
        {
            logger.LogInformation("New content for file {FileAssetId} matched its current version {FileVersionNumber} and stored no version", fileId, current.Number);

            return UploadKind.Unchanged;
        }

        var version = NewVersion(fileId, current.Number + 1, fileVersionId, mediaType, blob);

        context.FileVersions.Add(version);
        await context.SaveChangesAsync(token);

        logger.LogInformation("File version {FileVersionNumber} of {FileAssetId} was stored, {SizeBytes} bytes", version.Number, fileId, version.SizeBytes);

        await this.QueueSignatureChecks(current.FileAsset!.ActId, fileId, current.FileAsset.FileName, version.Number, token);

        return UploadKind.VersionAdded;
    }

    /// <summary>
    /// Queues the background verification of the stored version where its name is of a signed type, and of the current version
    /// of the detached signature (p7s) that signs the file by its name.
    /// </summary>
    private async Task QueueSignatureChecks(Guid actId, Guid fileId, string fileName, int number, CancellationToken token)
    {
        FileSignatureCheckKind? kind = Path.GetExtension(fileName).ToLowerInvariant() switch
        {
            ".zfo" => FileSignatureCheckKind.DataMessage,
            ".p7m" or ".p7s" or ".pdf" => FileSignatureCheckKind.Signers,
            _ => null,
        };

        if (kind is { } signedKind)
            this.QueueSignatureCheck(fileId, number, signedKind);

        var signature = await dbSession.Current.FileAssets
            .OfAct(actId)
            .Named(fileName + ".p7s")
            .Select(static file => new { file.Id, file.FileName, Version = file.Versions.Max(static version => version.Number) })
            .SingleOrDefaultAsync(token);

        if (signature is not null && string.Equals(DetachedSignatures.SignedFileName(signature.FileName), fileName, StringComparison.Ordinal))
            this.QueueSignatureCheck(signature.Id, signature.Version, FileSignatureCheckKind.Signers);
    }

    private void QueueSignatureCheck(Guid fileId, int version, FileSignatureCheckKind kind)
    {
        var check = new FileSignatureCheck { TenantId = userContext.TenantId, UserId = userContext.UserId, FileId = fileId, Version = version, Kind = kind };

        // The unbounded channel is never completed, so it takes every check.
        _ = signatureChecks.Writer.TryWrite(check);
    }

    private void ForgetLostRace()
    {
        dbSession.Current.ChangeTracker.Clear();

        logger.LogWarning("A concurrent upload took the file name, the version number or the main file mark; the upload retries");
    }

    private async Task<FileListItem> ReadListItem(Guid fileId, CancellationToken token)
    {
        return await dbSession.Current.FileAssets
            .WithId(fileId)
            .AsListItems()
            .SingleAsync(token);
    }
}
