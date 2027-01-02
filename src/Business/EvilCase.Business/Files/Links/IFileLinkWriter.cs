using EvilBrains.EvilCase.Domain.Files;

namespace EvilBrains.EvilCase.Business.Files.Links;

public interface IFileLinkWriter
{
    /// <summary>
    /// A link for the caller's user and tenant, valid <see cref="FileLinkWriter.Lifetime"/>; refused where the target, or
    /// the version or part a download names, is unknown in the tenant. A signed revision download names its signature.
    /// </summary>
    public Task<FileLinkCreateResult> CreateFileLink(FileLinkKind kind, Guid targetId, int? version, int? signature, string? part, Guid apiTokenId, CancellationToken token);

    /// <summary>
    /// The link the secret names, deleted by the same statement that reads it.
    /// </summary>
    public Task<FileLinkConsumeResult> ConsumeFileLink(string secret, CancellationToken token);

    public Task DeleteExpiredFileLinks(CancellationToken token);
}
