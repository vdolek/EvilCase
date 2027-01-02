namespace EvilBrains.EvilCase.Business.Files.Text;

public interface IFileTextWriter
{
    /// <summary>
    /// Has the text of the file's current version, or of the part inside it, made again, as the caller. The text there is stays until the new one is made.
    /// </summary>
    public Task<FileTextRequestOutcome> RequestFileText(Guid fileId, string part, CancellationToken token);
}
