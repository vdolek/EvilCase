using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.Business.Tracing;
using EvilBrains.EvilCase.Data.DbContexts;
using EvilBrains.EvilCase.Data.Entities;
using EvilBrains.EvilCase.Files;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace EvilBrains.EvilCase.Business.Files.Signatures;

internal sealed class FileSignerReader(
    IDbSession dbSession,
    IFileBlobStore blobStore,
    [FromKeyedServices(SignatureTrust.QualifiedKey)] SignatureTrust trust,
    ISignatureRevocation revocation,
    TimeProvider timeProvider,
    IMemoryCache cache,
    ILogger<FileSignerReader> logger) : IFileSignerReader
{
    private static readonly TimeSpan ValidLifetime = TimeSpan.FromHours(1);

    private static readonly TimeSpan InvalidLifetime = TimeSpan.FromHours(24);

    public async Task<FileSignersResponse?> ListFileSigners(Guid fileId, int? version, CancellationToken token)
    {
        var (file, answer) = await this.ReadSignatureFile(fileId, version, token);
        if (file is null)
            return answer;

        var content = await blobStore.ReadFileBlobBytes(file.Version.StoragePath, file.Version.SizeBytes, token);
        if (content is null)
            return null;

        if (PdfSignatures.IsPdf(content))
            return PdfSignatures.List(content);

        var response = CmsSigners.Read(content);
        if (response.Problem is not null || !DetachedSignatures.IsDetached(content))
            return response;

        return response with { SignedFile = file.SignedFile, SignedFileProblem = file.PairingProblem };
    }

    public async Task<FileSignersResponse?> VerifyFileSigners(Guid fileId, int? version, CancellationToken token)
    {
        var (file, answer) = await this.ReadSignatureFile(fileId, version, token);
        if (file is null)
            return answer;

        var (signedFile, pairingProblem) = (file.SignedFile, file.PairingProblem);

        // A detached signature is verified against the current version of the file it signs.
        var signedVersion = signedFile is null
            ? null
            : await dbSession.Current.FileVersions.ReadFileVersion(signedFile.FileId, version: null, token);

        if (signedFile is not null && signedVersion is null)
            (signedFile, pairingProblem) = (null, DetachedSignatureProblem.Missing);

        // A rename, an upload or a new version that pairs the signature with other content makes another key.
        // The key holds no tenant: the cache is read only after the tenant-filtered row.
        var key = (file.Version.Id, signedVersion?.Id);
        var first = FirstVerifications.Of(file.Version);

        if (cache.TryGetValue(CacheKey(key), out FileSignersResponse? cached))
            return cached! with { FirstVerification = first };

        using var span = Spans.Source.StartActivity("Verify file signers");
        span?.SetTag("evilcase.FileId", file.Version.FileAssetId);
        span?.SetTag("evilcase.Version", file.Version.Number);

        var response = await this.ReadAndVerify(file.Version, signedVersion, signedFile, pairingProblem, token);
        if (response is null)
            return null;

        span?.SetTag("evilcase.SignerCount", response.Signers.Count);

        var verdicts = response.Problem?.ToString()
            ?? string.Join(", ", response.Signers.Select(static signer => signer.Problem is { } problem ? $"{signer.State} {problem}" : $"{signer.State}"));

        logger.LogInformation("Signers of file {FileAssetId} verified against file {SignedFileAssetId} as {SignerVerdicts}", file.Version.FileAssetId, signedFile?.FileId, verdicts);

        var conclusive = response.Problem is null
            && response.Signers.Count > 0
            && !response.Signers.Any(static signer => signer.State == FileSignatureState.Unverifiable);

        if (first is null && conclusive)
        {
            var valid = response.Signers.All(static signer => signer.State == FileSignatureState.Valid);
            first = await FirstVerifications.Record(dbSession.Current, file.Version.Id, valid, timeProvider.GetUtcNow().UtcDateTime, token);
        }

        response = response with { FirstVerification = first };

        // An unverifiable signer is asked for again on the next read.
        if (!response.Signers.Any(static signer => signer.State == FileSignatureState.Unverifiable))
        {
            var lifetime = response.Signers.Any(static signer => signer.State == FileSignatureState.Valid) ? ValidLifetime : InvalidLifetime;
            cache.Set(CacheKey(key), response, lifetime);
        }

        return response;
    }

    private static (string, (Guid, Guid?)) CacheKey((Guid, Guid?) key)
    {
        return (nameof(FileSignerReader), key);
    }

    /// <summary>
    /// The signature's version paired with the act's files; without it, the answer: null where unknown, otherwise too large.
    /// </summary>
    private async Task<(SignatureFile? File, FileSignersResponse? Answer)> ReadSignatureFile(Guid fileId, int? version, CancellationToken token)
    {
        var context = dbSession.Current;

        var fileVersion = await context.FileVersions.ReadFileVersion(fileId, version, token);
        if (fileVersion is null)
            return (null, null);

        if (fileVersion.SizeBytes > FileLimits.MaxReadBytes)
            return (null, new FileSignersResponse { Problem = FileSignersProblem.TooLarge, Signers = [] });

        var actFiles = await context.FileAssets
            .OfAct(fileVersion.FileAsset!.ActId)
            .AsListItems()
            .ToListAsync(token);

        var (signedFile, pairingProblem) = DetachedSignatures.Pair(fileVersion.FileAssetId, actFiles);

        return (new SignatureFile(fileVersion, signedFile, pairingProblem), null);
    }

    private async Task<FileSignersResponse?> ReadAndVerify(
        FileVersion signatureVersion, FileVersion? signedVersion, FileListItem? signedFile, DetachedSignatureProblem? pairingProblem, CancellationToken token)
    {
        var cms = await blobStore.ReadFileBlobBytes(signatureVersion.StoragePath, signatureVersion.SizeBytes, token);
        if (cms is null)
            return null;

        var now = timeProvider.GetUtcNow().UtcDateTime;

        if (PdfSignatures.IsPdf(cms))
            return PdfSignatures.Verify(cms, trust, revocation, now);

        if (!DetachedSignatures.IsDetached(cms))
            return SignedFileSignature.Verify(cms, signedContent: null, trust, revocation, now);

        var listed = CmsSigners.Read(cms);

        if (pairingProblem is { } problem)
            return SignedFileSignature.Unverifiable(listed, FileSignerProblem.SignedFileMissing) with { SignedFileProblem = problem };

        if (signedVersion!.SizeBytes > FileLimits.MaxReadBytes)
            return SignedFileSignature.Unverifiable(listed, FileSignerProblem.SignedFileTooLarge) with { SignedFile = signedFile };

        var signedContent = await blobStore.ReadFileBlobBytes(signedVersion.StoragePath, signedVersion.SizeBytes, token);
        if (signedContent is null)
            return SignedFileSignature.Unverifiable(listed, FileSignerProblem.SignedFileMissing) with { SignedFileProblem = DetachedSignatureProblem.Missing };

        return SignedFileSignature.Verify(cms, signedContent, trust, revocation, now) with { SignedFile = signedFile };
    }

    private sealed record SignatureFile(FileVersion Version, FileListItem? SignedFile, DetachedSignatureProblem? PairingProblem);
}
