using System.Diagnostics;
using EvilBrains.EvilCase.Ai;
using EvilBrains.EvilCase.Api.Contract.Ai;
using EvilBrains.EvilCase.Data.DbContexts;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilCase.Business.Ai;

internal sealed class AiConnectionTester(IDbSession dbSession, IAiGateway gateway, IAiKeyReader keys) : IAiConnectionTester
{
    public async Task<AiConnectionTestResult> TestConnection(CancellationToken token)
    {
        if (await dbSession.Current.TenantAiSettings.SingleOrDefaultAsync(token) is not { } settings
            || await keys.ReadKey(token) is not { } apiKey)
        {
            return AiConnectionTestFailure.KeyMissing;
        }

        try
        {
            var models = await gateway.ListModels(settings.Provider, apiKey, token);

            return new AiConnectionTestResponse
            {
                FastModel = Check(models, settings.FastModel),
                StrongModel = Check(models, settings.StrongModel),
            };
        }
        catch (AiProviderException exception)
        {
            return exception.Failure switch
            {
                AiProviderFailure.KeyRejected => AiConnectionTestFailure.KeyRejected,
                AiProviderFailure.Unavailable or AiProviderFailure.RequestRejected or AiProviderFailure.SpendLimitReached or AiProviderFailure.ModelNotFound => AiConnectionTestFailure.ProviderUnavailable,
                _ => throw new UnreachableException(),
            };
        }
    }

    private static AiModelCheck Check(IReadOnlyList<AiProviderModel> models, string modelId)
    {
        var model = models.SingleOrDefault(model => string.Equals(model.Id, modelId, StringComparison.Ordinal));

        return new() { IsAvailable = model is not null, RetiresAt = model?.RetiresAt };
    }
}
