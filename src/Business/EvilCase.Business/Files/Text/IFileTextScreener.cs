using EvilBrains.EvilCase.Data.Entities;

namespace EvilBrains.EvilCase.Business.Files.Text;

internal interface IFileTextScreener
{
    /// <summary>
    /// Has the fast model check the wording taken from the queue for instructions meant for an AI and stores what it found, or
    /// leaves the wording in the queue for another attempt.
    /// </summary>
    public Task ScreenText(FileTextVersion wording, CancellationToken token);
}
