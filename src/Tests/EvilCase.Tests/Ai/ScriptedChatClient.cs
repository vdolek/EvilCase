using Microsoft.Extensions.AI;

namespace EvilBrains.EvilCase.Tests.Ai;

/// <summary>
/// A model that answers what the test wrote for it, call by call; the last answer repeats. It keeps the requests.
/// </summary>
internal sealed class ScriptedChatClient(params IReadOnlyList<Func<ChatResponse>> answers) : IChatClient
{
    private readonly List<(IReadOnlyList<ChatMessage> Messages, ChatOptions? Options)> requests = [];

    private readonly Lock gate = new();

    public IReadOnlyList<(IReadOnlyList<ChatMessage> Messages, ChatOptions? Options)> Requests
    {
        get
        {
            lock (this.gate)
                return [.. this.requests];
        }
    }

    public static Func<ChatResponse> Text(string text, ChatFinishReason? finishReason = null)
    {
        return () => new(new ChatMessage(ChatRole.Assistant, text)) { FinishReason = finishReason ?? ChatFinishReason.Stop, Usage = new() };
    }

    public static Func<ChatResponse> Failure(Exception exception)
    {
        return () => throw exception;
    }

    public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        int call;

        lock (this.gate)
        {
            call = this.requests.Count;
            this.requests.Add(([.. messages], options));
        }

        return Task.FromResult(answers[Math.Min(call, answers.Count - 1)]());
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
}
