using System.Diagnostics;
using EvilBrains.EvilCase.Ai;
using EvilBrains.EvilCase.Domain.Ai;
using EvilBrains.EvilCase.Domain.Users;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;

namespace EvilBrains.EvilCase.Business.Ai;

/// <summary>
/// Holds every call to the cap and records it. The ledger runs in a scope of its own: what was spent stays recorded even
/// where the feature rolls its transaction back.
/// </summary>
internal sealed class MeteredChatClient(IChatClient inner, AiCall call, IAiGateway gateway, IServiceScopeFactory scopes) : DelegatingChatClient(inner)
{
    /// <summary>
    /// The limit of an answer where the feature sets none.
    /// </summary>
    public const int DefaultMaxOutputTokens = 4096;

    public override async Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        await this.WithLedger(async ledger => await ledger.EnsureCallAllowed(cancellationToken));

        var response = await this.Call(messages, options, cancellationToken);
        var usage = response.Usage ?? throw new UnreachableException("Every provider reports the usage of an answered call.");
        var tokens = gateway.ReadTokens(call.Provider, usage);

        // The answer is paid for even if nobody waits for it any more.
        await this.WithLedger(async ledger => await ledger.RecordCall(call.Purpose, call.Provider, call.Model, tokens, CancellationToken.None));

        return response;
    }

    /// <summary>
    /// The usage comes with the end of a stream, so an abandoned one would go unrecorded.
    /// </summary>
    public override IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException("A metered client does not stream.");
    }

    /// <summary>
    /// The metadata name the model of the call, so a feature can say what made its result.
    /// </summary>
    public override object? GetService(Type serviceType, object? serviceKey = null)
    {
        return serviceKey is null && serviceType == typeof(ChatClientMetadata)
            ? new ChatClientMetadata(defaultModelId: call.Model.Id)
            : base.GetService(serviceType, serviceKey);
    }

    private async Task<ChatResponse> Call(IEnumerable<ChatMessage> messages, ChatOptions? options, CancellationToken token)
    {
        try
        {
            return await base.GetResponseAsync(messages, this.Limited(options), token);
        }
        catch (AiProviderException exception) when (StopOf(exception.Failure) is { } stop)
        {
            await this.WithLedger(async ledger => await ledger.RecordStop(stop, CancellationToken.None));

            throw;
        }
    }

    private static AiProviderStop? StopOf(AiProviderFailure failure)
    {
        return failure switch
        {
            AiProviderFailure.KeyRejected => AiProviderStop.KeyRejected,
            AiProviderFailure.SpendLimitReached => AiProviderStop.SpendLimitReached,
            AiProviderFailure.Unavailable or AiProviderFailure.RequestRejected or AiProviderFailure.ModelNotFound => null,
            _ => throw new UnreachableException(),
        };
    }

    private ChatOptions Limited(ChatOptions? options)
    {
        var limited = options?.Clone() ?? new ChatOptions();

        limited.MaxOutputTokens ??= DefaultMaxOutputTokens;

        // The usage is priced as the call's model, so the options cannot name another one.
        limited.ModelId = call.Model.Id;

        return limited;
    }

    private async Task WithLedger(Func<IAiLedger, Task> action)
    {
        await using var scope = scopes.CreateAsyncScope();

        var userContext = scope.ServiceProvider.GetRequiredService<IUserContext>();

        using var entered = userContext.Enter(call.TenantId, call.UserId);

        var ledger = scope.ServiceProvider.GetRequiredService<IAiLedger>();

        await action(ledger);
    }
}
