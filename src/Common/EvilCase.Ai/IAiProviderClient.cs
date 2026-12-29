using EvilBrains.EvilCase.Domain.Ai;
using Microsoft.Extensions.AI;

namespace EvilBrains.EvilCase.Ai;

/// <summary>
/// One implementation per provider, the only code that knows its SDK.
/// </summary>
internal interface IAiProviderClient
{
    public AiProvider Provider { get; }

    /// <inheritdoc cref="IAiGateway.ListModels"/>
    public Task<IReadOnlyList<AiProviderModel>> ListModels(string apiKey, CancellationToken token);

    public IChatClient CreateChatClient(string apiKey, string modelId);

    public AiTokens ReadTokens(UsageDetails usage);

    /// <summary>
    /// What an exception of the SDK means; <see langword="null"/> for one that is not the provider's.
    /// </summary>
    public AiProviderFailure? ReadFailure(Exception exception);
}
