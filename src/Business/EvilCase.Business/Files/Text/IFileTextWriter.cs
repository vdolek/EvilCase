namespace EvilBrains.EvilCase.Business.Files.Text;

public interface IFileTextWriter
{
    /// <summary>
    /// Has the text of the file's current version made again, as the caller. The text there is stays until the new one is made.
    /// </summary>
    public Task<FileTextRequestOutcome> RequestFileText(Guid fileId, CancellationToken token);
}
