using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.Data.DbContexts;
using EvilBrains.EvilCase.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilCase.Business.Files.Signatures;

internal static class FirstVerifications
{
    public static FirstSignatureVerification? Of(FileVersion version)
    {
        return version is { SignatureVerified: { } verified, SignatureValid: { } valid }
            ? new FirstSignatureVerification { Verified = verified, Valid = valid }
            : null;
    }

    /// <summary>
    /// Stores the verdict as the version's first unless one is stored already, and returns the stored one.
    /// </summary>
    public static async Task<FirstSignatureVerification> Record(ApplicationDbContext context, Guid fileVersionId, bool valid, DateTime now, CancellationToken token)
    {
        await context.FileVersions
            .Where(version => version.Id == fileVersionId)
            .Where(static version => version.SignatureVerified == null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(static version => version.SignatureVerified, now)
                    .SetProperty(static version => version.SignatureValid, valid),
                token);

        return await context.FileVersions
            .Where(version => version.Id == fileVersionId)
            .Select(static version => new FirstSignatureVerification { Verified = version.SignatureVerified!.Value, Valid = version.SignatureValid!.Value })
            .SingleAsync(token);
    }
}
