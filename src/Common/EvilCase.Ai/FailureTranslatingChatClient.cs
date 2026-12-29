using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;

namespace EvilBrains.EvilCase.Ai;

/// <summary>
/// Throws <see cref="AiProviderException"/> for an exception of the provider's SDK.
/// </summary>
internal sealed class FailureTranslatingChatClient(IChatClient inner, IAiProviderClient provider) : DelegatingChatClient(inner)
{
    public override async Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        try
        {
            return await base.GetResponseAsync(messages, options, cancellationToken);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested && provider.ReadFailure(exception) is { } failure)
        {
            throw new AiProviderException(failure, exception);
        }
    }

    public override async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await using var updates = base.GetStreamingResponseAsync(messages, options, cancellationToken).GetAsyncEnumerator(cancellationToken);

        // A yield cannot stand in a try with a catch.
        while (await this.MoveNext(updates, cancellationToken))
            yield return updates.Current;
    }

    private async Task<bool> MoveNext(IAsyncEnumerator<ChatResponseUpdate> updates, CancellationToken token)
    {
        try
        {
            return await updates.MoveNextAsync();
        }
        catch (Exception exception) when (!token.IsCancellationRequested && provider.ReadFailure(exception) is { } failure)
        {
            throw new AiProviderException(failure, exception);
        }
    }
}
