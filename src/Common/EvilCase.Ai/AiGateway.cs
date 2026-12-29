using EvilBrains.EvilCase.Domain.Ai;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;

namespace EvilBrains.EvilCase.Ai;

internal sealed class AiGateway(IEnumerable<IAiProviderClient> providers, IOptions<AiSettings> settings) : IAiGateway
{
    public AiModelOffer GetOffer(AiProvider provider)
    {
        return settings.Value.Providers[provider];
    }

    public async Task<IReadOnlyList<AiProviderModel>> ListModels(AiProvider provider, string apiKey, CancellationToken token)
    {
        var client = this.Client(provider);

        try
        {
            return await client.ListModels(apiKey, token);
        }
        catch (Exception exception) when (!token.IsCancellationRequested && client.ReadFailure(exception) is { } failure)
        {
            throw new AiProviderException(failure, exception);
        }
    }

    public IChatClient CreateChatClient(AiProvider provider, string apiKey, string modelId)
    {
        var client = this.Client(provider);

        return client
            .CreateChatClient(apiKey, modelId)
            .AsBuilder()

            // Set, not left to its default: an environment variable of the standard would switch the content on.
            .UseOpenTelemetry(sourceName: AiTelemetry.SourceName, configure: static telemetry => telemetry.EnableSensitiveData = false)
            .Use(inner => new FailureTranslatingChatClient(inner, client))
            .Build();
    }

    public AiTokens ReadTokens(AiProvider provider, UsageDetails usage)
    {
        return this.Client(provider).ReadTokens(usage);
    }

    private IAiProviderClient Client(AiProvider provider)
    {
        return providers.Single(client => client.Provider == provider);
    }
}
