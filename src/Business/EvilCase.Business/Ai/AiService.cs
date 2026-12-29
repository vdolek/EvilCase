using System.Diagnostics;
using EvilBrains.EvilCase.Ai;
using EvilBrains.EvilCase.Data.DbContexts;
using EvilBrains.EvilCase.Domain.Ai;
using EvilBrains.EvilCase.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;

namespace EvilBrains.EvilCase.Business.Ai;

internal sealed class AiService(IDbSession dbSession, IAiGateway gateway, IAiKeyReader keys, IUserContext userContext, IServiceScopeFactory scopes) : IAiService
{
    public async Task<IChatClient> CreateClient(AiPurpose purpose, AiModelTier tier, CancellationToken token)
    {
        if (await dbSession.Current.TenantAiSettings.SingleOrDefaultAsync(token) is not { IsEnabled: true } settings)
            throw new AiRefusedException(AiRefusal.Disabled);

        var modelId = tier switch
        {
            AiModelTier.Fast => settings.FastModel,
            AiModelTier.Strong => settings.StrongModel,
            _ => throw new UnreachableException(),
        };

        var model = gateway.GetOffer(settings.Provider).FindModel(modelId) ?? throw new AiRefusedException(AiRefusal.ModelNotOffered);
        var apiKey = await keys.ReadKey(token) ?? throw new AiRefusedException(AiRefusal.KeyMissing);

        var call = new AiCall
        {
            TenantId = userContext.TenantId,
            UserId = userContext.UserId,
            Purpose = purpose,
            Provider = settings.Provider,
            Model = model,
        };

        return new MeteredChatClient(gateway.CreateChatClient(settings.Provider, apiKey, model.Id), call, gateway, scopes);
    }
}
