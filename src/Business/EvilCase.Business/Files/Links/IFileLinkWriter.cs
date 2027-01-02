namespace EvilBrains.EvilCase.Business.Files.Links;

public interface IFileLinkWriter
{
    /// <summary>
    /// A link for the caller's user and tenant, valid <see cref="FileLinkWriter.Lifetime"/>; refused where the target, or
    /// the version or part it names, is unknown in the tenant. A link with a part or to a text holds the version current at this moment
    /// where it names none.
    /// </summary>
    public Task<FileLinkCreateResult> CreateFileLink(FileLinkTarget target, Guid apiTokenId, CancellationToken token);

    /// <summary>
    /// The link the secret names, deleted by the same statement that reads it.
    /// </summary>
    public Task<FileLinkConsumeResult> ConsumeFileLink(string secret, CancellationToken token);

    public Task DeleteExpiredFileLinks(CancellationToken token);
}
