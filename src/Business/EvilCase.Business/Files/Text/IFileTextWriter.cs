using EvilBrains.EvilCase.Domain.Ai;
using EvilBrains.EvilCase.Domain.Files;

namespace EvilBrains.EvilCase.Business.Files.Text;

public interface IFileTextWriter
{
    /// <summary>
    /// Has the text of the file's current version, or of the part inside it, made again, as the caller. The text there is stays
    /// until the new one is made. A PDF or an image goes to the model of the tier, by default the one of the settings; of a PDF
    /// also a single page.
    /// </summary>
    public Task<FileTextRequestOutcome> RequestFileText(Guid fileId, string part, AiModelTier? model, int? page, CancellationToken token);

    /// <summary>
    /// Stores the text as a new wording of the current version, or of the part inside it, and stops a run under way. Where a
    /// version is named, it must still be the current one.
    /// </summary>
    public Task<FileTextWriteResult> WriteFileText(Guid fileId, int? version, string part, string text, FileTextSource source, CancellationToken token);

    /// <summary>
    /// Stores an older wording of the current version again as its newest one, with the source it has.
    /// </summary>
    public Task<FileTextWriteResult> RestoreFileText(Guid fileId, string part, int textVersion, CancellationToken token);
}
