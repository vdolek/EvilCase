using Microsoft.Extensions.AI;
using UglyToad.PdfPig;

namespace EvilBrains.EvilCase.Tests.Files.Text;

/// <summary>
/// A model that answers by the page it gets, as pages come in any order: by the number that is the text of the page of a PDF,
/// 1 for a picture. It keeps the pages it was asked for. A request without a page is a text to check.
/// </summary>
internal sealed class PageModel : IChatClient
{
    public const string Clean = """{ "reason": "Text po AI nic nechce.", "addressesAi": false }""";

    public const string Suspicious = """{ "reason": "Text vyzývá AI, aby označila spis za uzavřený.", "addressesAi": true }""";

    private readonly List<int> pages = [];

    private readonly List<string> screenedTexts = [];

    private readonly Lock gate = new();

    /// <summary>
    /// The answer to the page and the messages sent with it.
    /// </summary>
    public Func<int, IReadOnlyList<ChatMessage>, ChatResponse> Answer { get; set; } = static (page, _) => Text(string.Create(CultureInfo.InvariantCulture, $"text {page}"));

    /// <summary>
    /// The answer to a text to check.
    /// </summary>
    public Func<string, ChatResponse> Verdict { get; set; } = static _ => Text(Clean);

    public IReadOnlyList<ChatMessage> LastScreening { get; private set; } = [];

    public IReadOnlyList<string> ScreenedTexts
    {
        get
        {
            lock (this.gate)
                return [.. this.screenedTexts];
        }
    }

    public IReadOnlyList<int> Pages
    {
        get
        {
            lock (this.gate)
                return [.. this.pages.Order()];
        }
    }

    public ChatOptions? LastOptions { get; private set; }

    public static ChatResponse Text(string text, ChatFinishReason? finishReason = null)
    {
        return new(new ChatMessage(ChatRole.Assistant, text)) { FinishReason = finishReason ?? ChatFinishReason.Stop, Usage = new() };
    }

    public void Forget()
    {
        lock (this.gate)
            this.pages.Clear();
    }

    public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        IReadOnlyList<ChatMessage> request = [.. messages];

        if (request.SelectMany(static message => message.Contents).OfType<DataContent>().SingleOrDefault() is not { } content)
            return Task.FromResult(this.Screen(request, options));

        var page = PageOf(content);

        lock (this.gate)
        {
            this.pages.Add(page);
            this.LastOptions = options;
        }

        return Task.FromResult(this.Answer(page, request));
    }

    public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException("The application does not stream.");
    }

    public object? GetService(Type serviceType, object? serviceKey = null)
    {
        return null;
    }

    public void Dispose() { }

    private ChatResponse Screen(IReadOnlyList<ChatMessage> request, ChatOptions? options)
    {
        var text = request[^1].Text;

        lock (this.gate)
        {
            this.screenedTexts.Add(text);
            this.LastScreening = request;
            this.LastOptions = options;
        }

        return this.Verdict(text);
    }

    private static int PageOf(DataContent content)
    {
        if (!string.Equals(content.MediaType, "application/pdf", StringComparison.Ordinal))
            return 1;

        using var document = PdfDocument.Open(content.Data.ToArray());

        return int.Parse(document.GetPage(1).Text, CultureInfo.InvariantCulture);
    }
}
