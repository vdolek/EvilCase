using EvilBrains.EvilCase.Api.Contract.Files;

namespace EvilBrains.EvilCase.Business.Files;

public interface IFileReader
{
    /// <summary>
    /// Null where the act is unknown; empty where it has no files.
    /// </summary>
    public Task<FileListResponse?> ListActFiles(Guid actId, CancellationToken token);

    /// <summary>
    /// The current version where none is named; null where the file or the version is unknown or its blob is gone.
    /// </summary>
    public Task<FileDownload?> OpenFileContent(Guid fileId, int? version, CancellationToken token);

    /// <summary>
    /// A file inside the version, by its path from the listing of texts; null also where the version has no such part listed.
    /// </summary>
    public Task<FileDownload?> OpenFilePart(Guid fileId, int? version, string part, CancellationToken token);

    /// <summary>
    /// The earlier revision of a stored PDF the numbered signature covers; the current version where none is named; null where
    /// the file or the version is unknown, its blob is gone, it is over the read limit, is no PDF, or no signature of that
    /// number covers an earlier revision.
    /// </summary>
    public Task<FileDownload?> OpenFileSignedRevision(Guid fileId, int? version, int number, CancellationToken token);

    /// <summary>
    /// Null where the file is unknown.
    /// </summary>
    public Task<FileVersionListResponse?> ListFileVersions(Guid fileId, CancellationToken token);
}
