namespace EvilBrains.EvilCase.Business.Files.Text;

public interface IFileTextReader
{
    /// <summary>
    /// Where the text of a file version stands and one page of it; the current version and its current wording where none is
    /// named.
    /// </summary>
    public Task<FileTextResult> ReadFileText(Guid fileId, int? version, int? textVersion, int page, CancellationToken token);
}
