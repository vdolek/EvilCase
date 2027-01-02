using EvilBrains.EvilCase.Api.Contract.Files;

namespace EvilBrains.EvilCase.Business.Files.Text;

public interface IFileTextReader
{
    /// <summary>
    /// Where the text of a file version, or of the part inside it, stands and one page of it; the current version and its
    /// current wording where none is named, the file itself where the part is empty.
    /// </summary>
    public Task<FileTextResult> ReadFileText(Guid fileId, int? version, string part, int? textVersion, int page, CancellationToken token);

    /// <summary>
    /// The texts of a file version and of every part inside it; null where the file or the version is unknown.
    /// </summary>
    public Task<FileTextListResponse?> ListFileTexts(Guid fileId, int? version, CancellationToken token);

    /// <summary>
    /// The wordings of the text of a file version, or of the part inside it.
    /// </summary>
    public Task<FileTextVersionListResult> ListFileTextVersions(Guid fileId, int? version, string part, CancellationToken token);

    /// <summary>
    /// The files whose current version misses a text.
    /// </summary>
    public Task<MissingFileTextListResponse> ListMissingFileTexts(MissingFileTextListRequest request, CancellationToken token);
}
