using System.Buffers.Text;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using EvilBrains.EvilCase.Business.Entities;
using EvilBrains.EvilCase.Business.Files.Text;
using EvilBrains.EvilCase.Business.Tracing;
using EvilBrains.EvilCase.Data.DbContexts;
using EvilBrains.EvilCase.Data.Entities;
using EvilBrains.EvilCase.Domain.Files;
using EvilBrains.EvilCase.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EvilBrains.EvilCase.Business.Files.Links;

/// <summary>
/// The secret is 256 random bits stored as SHA-256, like an API token. Nothing here logs it.
/// </summary>
internal sealed class FileLinkWriter(IDbSession dbSession, IUserContext userContext, TimeProvider timeProvider, ILogger<FileLinkWriter> logger)
    : IFileLinkWriter
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(10);

    private const int SecretSizeInBytes = 32;

    public async Task<FileLinkCreateResult> CreateFileLink(FileLinkTarget target, Guid apiTokenId, CancellationToken token)
    {
        var context = dbSession.Current;

        var version = target.Version;

        var targetExists = target.Kind switch
        {
            FileLinkKind.Download or FileLinkKind.SignedRevisionDownload or FileLinkKind.TextUpload => await HasVersion(),
            FileLinkKind.ActUpload => await context.Acts.Exists(target.TargetId, token),
            FileLinkKind.VersionUpload => await context.FileAssets.Exists(target.TargetId, token),
            _ => throw new UnreachableException(),
        };

        if (!targetExists)
            return FileLinkCreateFailure.TargetNotFound;

        var secret = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(SecretSizeInBytes));
        var expires = timeProvider.GetUtcNow().UtcDateTime + Lifetime;

        var link = new FileLink
        {
            SecretHash = Hash(secret),
            TenantId = userContext.TenantId,
            UserId = userContext.UserId,
            ApiTokenId = apiTokenId,
            Kind = target.Kind,
            TargetId = target.TargetId,
            Version = version,
            Signature = target.Signature,
            Part = target.Part,
            WithoutModel = target.WithoutModel,
            Expires = expires,
        };

        context.FileLinks.Add(link);
        await context.SaveChangesAsync(token);

        return new CreatedFileLink { Secret = secret, Expires = expires };

        async Task<bool> HasVersion()
        {
            if (await context.FileVersions.ReadFileVersion(target.TargetId, target.Version, token) is not { } fileVersion)
                return false;

            // The path of a part and a text hold only for the version they were made for.
            if (target.Part is not null || target.Kind == FileLinkKind.TextUpload)
                version = fileVersion.Number;

            return target.Part is not { } part || await context.FileTexts.OfVersion(fileVersion.Id).OfPart(part).AnyAsync(token);
        }
    }

    public async Task<FileLinkConsumeResult> ConsumeFileLink(string secret, CancellationToken token)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;

        // One statement finds and spends the link, so two requests presenting it at once cannot both get it.
        var consumed = await dbSession.Current.FileLinks
            .FromSql($"""DELETE FROM "FileLinks" WHERE "SecretHash" = {Hash(secret)} RETURNING *""")
            .ToListAsync(token);

        if (consumed.SingleOrDefault() is not { } link || link.Expires <= now)
            return FileLinkConsumeFailure.NotFound;

        return new ConsumedFileLink
        {
            TenantId = link.TenantId,
            UserId = link.UserId,
            Kind = link.Kind,
            TargetId = link.TargetId,
            Version = link.Version,
            Signature = link.Signature,
            Part = link.Part,
            WithoutModel = link.WithoutModel,
        };
    }

    public async Task DeleteExpiredFileLinks(CancellationToken token)
    {
        using var span = Spans.Source.StartActivity("Remove expired file links");

        var now = timeProvider.GetUtcNow().UtcDateTime;

        var removed = await dbSession.Current.FileLinks
            .Where(link => link.Expires <= now)
            .ExecuteDeleteAsync(token);

        span?.SetTag("links", removed);
        logger.LogInformation("Removed {LinkCount} expired file links", removed);
    }

    private static string Hash(string secret)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(secret)));
    }
}
