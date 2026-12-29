using EvilBrains.EvilCase.Domain.Ai;
using Microsoft.Extensions.AI;

namespace EvilBrains.EvilCase.Ai;

/// <summary>
/// The only way to a model provider. It knows no tenant and keeps no key.
/// </summary>
public interface IAiGateway
{
    /// <summary>
    /// The models the application has prices for.
    /// </summary>
    public AiModelOffer GetOffer(AiProvider provider);

    /// <summary>
    /// The models the key may use. The call costs nothing and verifies the key.
    /// </summary>
    /// <exception cref="AiProviderException">The provider refused the key or did not answer.</exception>
    public Task<IReadOnlyList<AiProviderModel>> ListModels(AiProvider provider, string apiKey, CancellationToken token);

    /// <summary>
    /// A client whose every call is traced and fails with <see cref="AiProviderException"/>.
    /// </summary>
    public IChatClient CreateChatClient(AiProvider provider, string apiKey, string modelId);

    public AiTokens ReadTokens(AiProvider provider, UsageDetails usage);
}
