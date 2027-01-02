using EvilBrains.EvilCase.Ai;
using EvilBrains.EvilCase.Domain.Files;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EvilBrains.EvilCase.Business.Files.Text;

internal sealed class PageTranscriber(IOptions<FileTextSettings> settings, ILogger<PageTranscriber> logger) : IPageTranscriber, IDisposable
{
    // The densest page takes one answer.
    private const int MaxAnswers = 4;

    private static readonly TimeSpan Timeout = TimeSpan.FromMinutes(10);

    private readonly SemaphoreSlim slots = new(settings.Value.ConcurrentPages);

    public async Task<string> TranscribePage(IChatClient client, PageSource source, int page, CancellationToken token)
    {
        await this.slots.WaitAsync(token);

        try
        {
            if (this.ReadOrDefault(source, page) is not { } content)
                return FileTextForm.FailedPage;

            using var limit = CancellationTokenSource.CreateLinkedTokenSource(token);
            limit.CancelAfter(Timeout);

            if (await Ask(client, content, limit.Token) is { } transcript)
                return transcript;

            logger.LogWarning("The model refused page {Page} or did not finish it", page);
        }
        catch (AiProviderException exception) when (exception.Failure == AiProviderFailure.RequestRejected)
        {
            logger.LogWarning("The provider rejected page {Page}", page);
        }
        finally
        {
            this.slots.Release();
        }

        return FileTextForm.FailedPage;
    }

    public void Dispose()
    {
        this.slots.Dispose();
    }

    private DataContent? ReadOrDefault(PageSource source, int page)
    {
        try
        {
            return source.Read(page);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            // The parser's message can quote the document.
            logger.LogWarning("Page {Page} does not read", page);

            return null;
        }
    }

    // Null where the model refuses the page or never comes to its end.
    private static async Task<string?> Ask(IChatClient client, DataContent content, CancellationToken token)
    {
        var messages = PageTranscription.Messages(content).ToList();
        var transcript = "";

        for (var answer = 0; answer < MaxAnswers; answer++)
        {
            var response = await client.GetResponseAsync(messages, PageTranscription.Options(), token);

            if (response.FinishReason == ChatFinishReason.ContentFilter)
                return null;

            transcript += response.Text;

            if (response.FinishReason != ChatFinishReason.Length)
                return PageTranscription.Clean(transcript);

            messages.AddRange(response.Messages);
            messages.Add(new(ChatRole.User, PageTranscription.Continue));
        }

        return null;
    }
}
