using System.Diagnostics;
using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.Business.Tracing;
using EvilBrains.EvilCase.Data.DbContexts;
using EvilBrains.EvilCase.Files;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace EvilBrains.EvilCase.Business.Files.Signatures;

internal sealed class FileSignatureReader(
    IDbSession dbSession,
    IFileBlobStore blobStore,
    SignatureTrust trust,
    ISignatureRevocation revocation,
    TimeProvider timeProvider,
    IMemoryCache cache,
    ILogger<FileSignatureReader> logger) : IFileSignatureReader
{
    private static readonly TimeSpan ValidLifetime = TimeSpan.FromHours(1);

    private static readonly TimeSpan InvalidLifetime = TimeSpan.FromHours(24);

    public async Task<FileSignatureResponse?> ReadFileSignature(Guid fileId, int? version, CancellationToken token)
    {
        // The tenant-filtered row comes first, so a cached verdict never reaches another tenant.
        var fileVersion = await dbSession.Current.FileVersions.ReadFileVersion(fileId, version, token);
        if (fileVersion is null)
            return null;

        var first = FirstVerifications.Of(fileVersion);

        if (cache.TryGetValue(CacheKey(fileVersion.Id), out FileSignatureResponse? cached))
            return cached! with { FirstVerification = first };

        using var span = Spans.Source.StartActivity("Verify data message signature");
        span?.SetTag("evilcase.FileId", fileVersion.FileAssetId);
        span?.SetTag("evilcase.Version", fileVersion.Number);

        var signature = await this.ReadAndVerify(fileVersion.StoragePath, fileVersion.SizeBytes, token);
        if (signature is null)
            return null;

        logger.LogInformation("Signature of file {FileAssetId} version {FileVersionNumber} verified as {SignatureState} {SignatureProblem}", fileVersion.FileAssetId, fileVersion.Number, signature.State, signature.Problem);

        // A file that is no data message has no seal to judge; a signed file's verdict comes from its signers.
        if (first is null && signature.State != FileSignatureState.Unverifiable && signature.Problem != FileSignatureProblem.NotDataMessage)
            first = await FirstVerifications.Record(dbSession.Current, fileVersion.Id, signature.State == FileSignatureState.Valid, timeProvider.GetUtcNow().UtcDateTime, token);

        signature = signature with { FirstVerification = first };

        TimeSpan? lifetime = signature.State switch
        {
            FileSignatureState.Valid => ValidLifetime,
            FileSignatureState.Invalid => InvalidLifetime,
            FileSignatureState.Unverifiable => null,
            _ => throw new UnreachableException(),
        };

        if (lifetime is { } cacheLifetime)
            cache.Set(CacheKey(fileVersion.Id), signature, cacheLifetime);

        return signature;
    }

    private static (string, Guid) CacheKey(Guid fileVersionId)
    {
        return (nameof(FileSignatureReader), fileVersionId);
    }

    private async Task<FileSignatureResponse?> ReadAndVerify(string storagePath, long sizeBytes, CancellationToken token)
    {
        if (sizeBytes > FileLimits.MaxDataMessageBytes)
            return new FileSignatureResponse { State = FileSignatureState.Unverifiable, Problem = FileSignatureProblem.TooLarge };

        var content = await blobStore.ReadFileBlobBytes(storagePath, sizeBytes, token);

        return content is null ? null : DataMessageSignature.Verify(content, trust, revocation);
    }
}
