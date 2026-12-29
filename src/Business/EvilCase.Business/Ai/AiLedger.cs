using EvilBrains.EvilCase.Data.DbContexts;
using EvilBrains.EvilCase.Data.Entities;
using EvilBrains.EvilCase.Domain.Ai;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilCase.Business.Ai;

internal sealed class AiLedger(IDbSession dbSession, TimeProvider timeProvider) : IAiLedger
{
    public async Task EnsureCallAllowed(CancellationToken token)
    {
        var context = dbSession.Current;

        if (await context.TenantAiSettings.SingleOrDefaultAsync(token) is not { IsEnabled: true } settings)
            throw new AiRefusedException(AiRefusal.Disabled);

        var period = AiSpendPeriod.Containing(settings.PeriodStart, timeProvider.GetUtcNow().UtcDateTime);

        var spent = await context.AiUsages
            .InPeriod(period)
            .SumAsync(static usage => usage.Cost, token);

        if (AiCap.State(spent, settings.MonthlyCap) == AiCapState.Reached)
            throw new AiRefusedException(AiRefusal.CapReached);
    }

    public async Task RecordCall(AiPurpose purpose, AiProvider provider, AiModel model, AiTokens tokens, CancellationToken token)
    {
        var context = dbSession.Current;

        context.AiUsages.Add(new AiUsage
        {
            Purpose = purpose,
            Provider = provider,
            Model = model.Id,
            InputTokens = tokens.Input,
            CacheReadTokens = tokens.CacheRead,
            CacheWriteTokens = tokens.CacheWrite,
            OutputTokens = tokens.Output,
            Cost = AiPricing.Cost(model, tokens),
        });

        await context.SaveChangesAsync(token);
    }
}
