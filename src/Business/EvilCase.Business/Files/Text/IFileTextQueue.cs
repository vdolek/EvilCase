using EvilBrains.EvilCase.Data.Entities;

namespace EvilBrains.EvilCase.Business.Files.Text;

/// <summary>
/// The texts waiting to be made; the queue is the rows of FileTexts themselves.
/// </summary>
internal interface IFileTextQueue
{
    /// <summary>
    /// Adds the text of a version about to be saved, for the caller to save in one write with it. Content an older version
    /// of the file carries takes over its current text; any other waits in the queue. No model makes its text where the upload
    /// said so.
    /// </summary>
    public Task AddFileText(FileVersion version, string fileName, bool withoutModel, CancellationToken token);

    /// <summary>
    /// Makes the texts of the file's versions that have none again, after a rename that changed the format.
    /// </summary>
    public Task RetryMissing(Guid fileId, string fileName, CancellationToken token);

    /// <summary>
    /// Tells the worker of texts already saved.
    /// </summary>
    public void Wake();

    /// <summary>
    /// Takes the next waiting text of any tenant and holds it for its lease; null where none waits.
    /// </summary>
    public Task<FileText?> TakeNextFileText(CancellationToken token);
}
