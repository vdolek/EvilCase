using System.Net;
using Anthropic;
using Anthropic.Exceptions;
using Anthropic.Models;
using Anthropic.Models.Messages;
using EvilBrains.EvilCase.Domain.Ai;
using Microsoft.Extensions.AI;

namespace EvilBrains.EvilCase.Ai.Providers;

internal sealed class AnthropicProviderClient(IHttpClientFactory httpClients) : IAiProviderClient
{
    public const string HttpClientName = "Anthropic";

    // Somebody waits for the answer at a screen; a model call keeps the SDK's own timeout and retries.
    private static readonly TimeSpan ListTimeout = TimeSpan.FromSeconds(10);

    // The limit set in the Console and an empty credit answer 400 with no code of their own; the documentation tells them by the
    // start of the message.
    private static readonly string[] SpentMessages = ["\"You have reached your specified ", "\"Your credit balance is too low"];

    public AiProvider Provider => AiProvider.Anthropic;

    public async Task<IReadOnlyList<AiProviderModel>> ListModels(string apiKey, CancellationToken token)
    {
        using var client = this.Client(apiKey);

        var models = client.Models.WithOptions(static options => options with { Timeout = ListTimeout, MaxRetries = 1 });
        var firstPage = await models.List(cancellationToken: token);
        var listed = new List<AiProviderModel>();

        await foreach (var model in firstPage.Paginate(token))
            listed.Add(new() { Id = model.ID, RetiresAt = model.RetiresAt?.UtcDateTime });

        return listed;
    }

    public IChatClient CreateChatClient(string apiKey, string modelId)
    {
        return this.Client(apiKey).AsIChatClient(modelId);
    }

    public AiTokens ReadTokens(UsageDetails usage)
    {
        // The SDK counts the cached tokens into the input and names the written ones after its own property.
        var cacheRead = usage.CachedInputTokenCount ?? 0;
        var cacheWrite = usage.AdditionalCounts?.GetValueOrDefault(nameof(Usage.CacheCreationInputTokens)) ?? 0;

        return new()
        {
            Input = (usage.InputTokenCount ?? 0) - cacheRead - cacheWrite,
            CacheRead = cacheRead,
            CacheWrite = cacheWrite,
            Output = usage.OutputTokenCount ?? 0,
        };
    }

    public AiProviderFailure? ReadFailure(Exception exception)
    {
        return exception switch
        {
            AnthropicEnforcedSpendLimitReachedException or AnthropicContractSpendLimitReachedException => AiProviderFailure.SpendLimitReached,
            AnthropicApiException { StatusCode: HttpStatusCode.PaymentRequired } => AiProviderFailure.SpendLimitReached,
            AnthropicApiException { StatusCode: HttpStatusCode.BadRequest } rejected when SpentMessages.Any(rejected.ResponseBody.Contains) => AiProviderFailure.SpendLimitReached,
            AnthropicApiException { StatusCode: HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden } => AiProviderFailure.KeyRejected,
            AnthropicApiException { StatusCode: HttpStatusCode.NotFound } => AiProviderFailure.ModelNotFound,
            AnthropicApiException { StatusCode: HttpStatusCode.RequestTimeout or HttpStatusCode.Conflict or HttpStatusCode.TooManyRequests or >= HttpStatusCode.InternalServerError } => AiProviderFailure.Unavailable,
            AnthropicApiException => AiProviderFailure.RequestRejected,

            // An error inside a stream, a lost connection and a timeout.
            AnthropicException or HttpRequestException or OperationCanceledException => AiProviderFailure.Unavailable,
            _ => null,
        };
    }

    private AnthropicClient Client(string apiKey)
    {
        return new()
        {
            ApiKey = apiKey,
            HttpClient = httpClients.CreateClient(HttpClientName),

            // The gateway traces the calls; the SDK's own spans can carry the content.
            OpenTelemetry = false,
        };
    }
}
