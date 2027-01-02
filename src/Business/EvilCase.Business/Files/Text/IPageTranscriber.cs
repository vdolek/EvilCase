using Microsoft.Extensions.AI;

namespace EvilBrains.EvilCase.Business.Files.Text;

internal interface IPageTranscriber
{
    /// <summary>
    /// The transcript of the page, or <see cref="Domain.Files.FileTextForm.FailedPage"/> where another attempt would end the
    /// same. Waits for its turn among all pages of the application. Throws where the failure can pass.
    /// </summary>
    public Task<string> TranscribePage(IChatClient client, PageSource source, int page, CancellationToken token);
}
