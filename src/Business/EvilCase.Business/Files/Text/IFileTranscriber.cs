using EvilBrains.EvilCase.Data.Entities;

namespace EvilBrains.EvilCase.Business.Files.Text;

internal interface IFileTranscriber
{
    /// <summary>
    /// Has the model transcribe the next pages of the text taken from the queue. Stores the text after the last one, otherwise
    /// puts the text back with the pages finished so far, so that long files take turns.
    /// </summary>
    public Task TranscribePages(FileText text, CancellationToken token);
}
